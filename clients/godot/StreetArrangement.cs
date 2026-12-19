using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;

internal partial class StreetWorld
{
    private Control? arrangePanel;
    private bool arranging,tracking,dragPlacement;
    private string? chosenItem;
    private string arrangeNote="";
    private int arrangeLevel,turns,listOffset;
    private Vector2 pointer,dragStart,mapOrigin;
    private float planScale;
    private Rect2 planRect;
    private readonly List<(Rect2 Bounds,Action Press)> arrangeButtons=[];
    private Vector2 OnPlan(float x,float z)=>mapOrigin+new Vector2(x,-z)*planScale;
    private Rect2 ItemRect(Furnishing p)=>new(OnPlan(p.X-p.HalfX,p.Z+p.HalfZ),new Vector2(p.HalfX,p.HalfZ)*2*planScale);

    private void OpenArrangement(string? id=null)
    {
        if(inventory==null || stair>=0)return;
        ResetControls();showJournal=false;hud.Visible=true;
        if(arrangePanel==null)
        {
            arrangePanel=new Control{MouseFilter=Control.MouseFilterEnum.Stop};
            hud.AddChild(arrangePanel);
            arrangePanel.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            arrangePanel.Draw+=DrawArrangement;
        }
        arranging=true;arrangeLevel=storey;listOffset=0;
        arrangePanel.Visible=true;arrangePanel.MoveToFront();
        SelectItem(id);
        if(locked)arrangeNote="Save unavailable. Read only.";
        else if(inventory.Skipped>0)arrangeNote=$"{inventory.Skipped} past moves no longer fit.";
    }
    private void CloseArrangement()
    {
        if(!arranging)return;
        arranging=false;chosenItem=null;tracking=false;dragPlacement=false;
        arrangePanel!.Visible=false;ResetControls();SetEye();
    }
    private void SelectItem(string? id)
    {
        chosenItem=id;tracking=dragPlacement=false;arrangeNote="";
        if(id!=null)
        {
            var item=inventory!.Items[id];
            turns=item.Position.Turns;
            pointer=OnPlan(item.Position.X,item.Position.Z);
            if(item.Handling==Handling.Fixed)arrangeNote="Built into the house.";
        }
        arrangePanel!.QueueRedraw();
    }
    private void NextRoomLevel(int delta)
    {
        arrangeLevel=(arrangeLevel+delta+layout.Rooms.Length)%layout.Rooms.Length;
        listOffset=0;tracking=false;arrangeNote="";
    }
    private void RotateObject()
    {
        if(chosenItem==null || inventory!.Items[chosenItem].Handling==Handling.Fixed)return;
        turns=(turns+1)%4;
        if(!tracking)
        {
            var p=inventory.Items[chosenItem].Position;
            pointer=OnPlan(p.X,p.Z);
        }
        tracking=true;arrangeNote="";
    }
    private ObjectMove Target(Vector2 point)
    {
        var pos=(point-mapOrigin)/planScale;
        var item=inventory!.Items[chosenItem!];
        float x=MathF.Round(pos.X*40)/40,z=-MathF.Round(pos.Y*40)/40;
        var src=item.Position;
        bool swap=(turns-src.Turns)%2!=0;
        float w=swap?src.HalfZ:src.HalfX,d=swap?src.HalfX:src.HalfZ;
        float edge=layout.Width/2-w-.105f;
        if(edge>0)x=Math.Clamp(x,-edge,edge);
        if(layout.Depth>=2*d+.2f)z=Math.Clamp(z,d+.10f,layout.Depth-d-.10f);
        if(item.Handling==Handling.Portable)
        {
            foreach(var host in inventory.Items.Values)
            {
                var f=host.Position;
                if(f.Level!=arrangeLevel || host.Top==0 || !ItemRect(f).HasPoint(point) || f.HalfX<w || f.HalfZ<d)continue;
                float dx=Math.Max(0,f.HalfX-w-.005f),dz=Math.Max(0,f.HalfZ-d-.005f);
                x=f.X+Math.Clamp(x-f.X,-dx,dx);z=f.Z+Math.Clamp(z-f.Z,-dz,dz);
                break;
            }
        }
        return new(plan.Year,chosenItem!,arrangeLevel,x,z,turns);
    }
    private Placement Proposed(ObjectMove move)
    {
        var result=inventory!.Preview(move);
        var p=result.Position;
        if(result.Valid && move.Level==storey && inventory.Items[move.Id].Handling==Handling.Furniture &&
            Math.Abs(feet.X-p.X)<p.HalfX+.16f && Math.Abs(feet.Y-p.Z)<p.HalfZ+.16f)
            result=result with {Error="You are standing here"};
        return result;
    }
    private void PutDown()
    {
        if(chosenItem==null || !planRect.HasPoint(pointer))return;
        var move=Target(pointer);var previewMove=Proposed(move);
        if(!previewMove.Valid){arrangeNote=previewMove.Error!;return;}
        var piece=inventory!.Items[chosenItem];
        if(move.Level==piece.Position.Level && move.Turns==piece.Position.Turns &&
            Math.Abs(move.X-piece.Position.X)<.0001f && Math.Abs(move.Z-piece.Position.Z)<.0001f)
        {SelectItem(null);return;}
        if(!SaveArrangement([..edits,move]))return;
        clock+=previewMove.Minutes/60f;
        if(life!=null && clock>=24)NextDate(clock%24);
        else clock%=24;
        TickPeople(0);
        SelectItem(null);arrangeNote=$"{piece.Kind} saved   ·   {previewMove.Minutes} min";
    }
    private bool ArrangementInput(InputEvent ev)
    {
        if(ev is InputEventKey {Pressed:true,Echo:false} k)
        {
            switch(k.Keycode)
            {
                case Key.M:CloseArrangement();break;
                case Key.Escape:if(chosenItem!=null)SelectItem(null);else CloseArrangement();break;
                case Key.R:RotateObject();break;
                case Key.Z:UndoPlacement();break;
                case Key.Pageup:NextRoomLevel(1);break;
                case Key.Pagedown:NextRoomLevel(-1);break;
                case Key.Enter:if(tracking)PutDown();break;
            }
        }
        if(ev is InputEventMouseMotion m && chosenItem!=null)
        {
            if(planRect.HasPoint(m.Position))
            {
                pointer=m.Position;tracking=true;arrangeNote="";
            }
        }
        if(ev is InputEventMouseButton b)
        {
            if(b.Pressed && b.ButtonIndex is MouseButton.WheelDown or MouseButton.WheelUp)
                listOffset=Math.Max(0,listOffset+(b.ButtonIndex==MouseButton.WheelDown?1:-1));
            if(b.Pressed && b.ButtonIndex==MouseButton.Right)SelectItem(null);
            if(b.ButtonIndex==MouseButton.Left && b.Pressed)
            {
                foreach(var button in arrangeButtons)
                    if(button.Bounds.HasPoint(b.Position))
                    {
                        button.Press();arrangePanel!.QueueRedraw();return true;
                    }
                if(planRect.HasPoint(b.Position))
                {
                    if(chosenItem!=null && inventory!.Items[chosenItem].Handling!=Handling.Fixed)
                    {
                        pointer=b.Position;tracking=true;PutDown();
                    }
                    else
                    {
                        var found=inventory!.Items.Values.Where(i=>i.Position.Level==arrangeLevel &&
                            ItemRect(i.Position).Grow(2).HasPoint(b.Position)).OrderByDescending(i=>i.Handling).FirstOrDefault();
                        SelectItem(found?.Id);dragStart=b.Position;dragPlacement=found?.Handling is Handling.Furniture or Handling.Portable;
                    }
                }
            }
            if(b.ButtonIndex==MouseButton.Left && !b.Pressed && dragPlacement)
            {
                dragPlacement=false;
                if(b.Position.DistanceTo(dragStart)>6 && planRect.HasPoint(b.Position)){pointer=b.Position;PutDown();}
            }
        }
        arrangePanel!.QueueRedraw();
        return ev is InputEventMouse or InputEventKey;
    }

    private void DrawArrangement()
    {
        if(!arranging || inventory==null || inside is not {} lot)return;
        var panel=arrangePanel!;var font=panel.GetThemeDefaultFont();
        float w=panel.Size.X,h=panel.Size.Y;
        float side=Math.Min(350,w*.38f),left=w-side-18;
        var ivory=new Color("F9EBD1");var mint=new Color("92DEBF");var gold=new Color("F4C36C");
        var dim=new Color("B0C8C5");var red=new Color("F49C88");
        void Text(float x,float y,string s,int px,Color color,float width=-1)=>
            panel.DrawString(font,new(x,y),s,HorizontalAlignment.Left,width,px,color);
        void Button(float x,float y,float width,string caption,Action press,bool active=false)
        {
            Rect2 box=new(x,y,width,32);
            panel.DrawRect(box,new Color(active?"397566":"243F46"));
            panel.DrawString(font,new(x,y+22),caption,HorizontalAlignment.Center,width,15,active?ivory:mint);
            arrangeButtons.Add((box,press));
        }
        arrangeButtons.Clear();
        panel.DrawRect(new Rect2(0,0,w,h),new Color("091922EE"));
        panel.DrawRect(new Rect2(left,16,side,h-32),new Color("142C35"));
        Text(26,41,$"{CityName.ToUpperInvariant()}    /    HOME {visitAddress}    /    Y{plan.Year}",15,mint);
        Text(26,78,"Arrange the household",26,ivory);
        Button(left-196,43,76,"Undo  Z",UndoPlacement);
        Button(left-304,43,96,ReturnToMap?"Map  Tab":"Back  Tab",()=>Leave(false));
        Button(left-112,43,96,"Done  M",CloseArrangement,true);
        float y0=116,span=Math.Max(80,h-235);
        planScale=Math.Min((left-110)/layout.Width,span/layout.Depth);
        mapOrigin=new(left*.5f,y0+(span+layout.Depth*planScale)*.5f);
        float half=layout.Width*.5f;
        planRect=new Rect2(OnPlan(-half,layout.Depth),new Vector2(layout.Width,layout.Depth)*planScale);
        panel.DrawRect(planRect.Grow(6),new Color("846747"));
        panel.DrawRect(planRect,new Color("D3B684"));
        for(float x=-half+.26f;x<half;x+=.26f)
            panel.DrawLine(OnPlan(x,0),OnPlan(x,layout.Depth),new Color("B89C6A"),1);
        panel.DrawRect(new Rect2(OnPlan(-.51f,layout.Depth),new Vector2(1.02f,layout.Depth)*planScale),new Color("8BBFA575"));
        var room=layout.Rooms[arrangeLevel];
        if(room.Partition>0)for(int sign=-1;sign<=1;sign+=2)
            panel.DrawLine(OnPlan(sign*.59f,room.Partition),OnPlan(sign*half,room.Partition),new Color("614831"),8);
        foreach(var flight in layout.Stairs.Where(s=>s.Serves(arrangeLevel)))
        {
            var stairBox=new Rect2(OnPlan(flight.X-flight.Half,flight.End),new Vector2(flight.Half*2,flight.End-flight.Start)*planScale);
            panel.DrawRect(stairBox,new Color("614D3D"));
            for(int j=0;j<flight.Steps;j++)
            {
                var a=stairBox.Position+Vector2.Down*j*stairBox.Size.Y/flight.Steps;
                panel.DrawLine(a,a+Vector2.Right*stairBox.Size.X,new Color("B7996D"),2);
            }
        }
        for(int face=0;face<4;face++)
        foreach(var pane in Windows(lot,arrangeLevel,face))
        {
            Vector2 Edge(float along)=>face<2?OnPlan(along,face==0?0:layout.Depth):OnPlan(face==2?half:-half,along);
            panel.DrawLine(Edge(pane.Along-pane.Half),Edge(pane.Along+pane.Half),new Color("86E3F7"),7);
        }
        if(arrangeLevel==0)panel.DrawLine(OnPlan(-.48f,0),OnPlan(.48f,0),mint,8);
        var items=inventory.Items.Values.Where(i=>i.Position.Level==arrangeLevel).OrderBy(i=>i.Handling).ToList();
        for(int j=0;j<items.Count;j++)
        {
            var piece=items[j];var rect=ItemRect(piece.Position);
            var color=piece.Handling switch {Handling.Portable=>new Color("B86738"),Handling.Fixed=>new Color("494B47"),_=>new Color("785139")};
            panel.DrawRect(rect,color);
            panel.DrawRect(rect,piece.Id==chosenItem?gold:ivory,false,piece.Id==chosenItem?3:1);
            if(rect.Size.X>=14 && rect.Size.Y>=14)
                Text(rect.Position.X+3,rect.Position.Y+14,(j+1).ToString(),12,ivory);
        }
        if(arrangeLevel==storey)
        {
            var here=OnPlan(feet.X,feet.Y);
            panel.DrawCircle(here,9,new Color("163F4A"));panel.DrawCircle(here,5,mint);
        }
        float sx=left+16,sw=side-32;
        Text(sx,46,$"FLOOR {arrangeLevel+1}  /  {layout.Rooms.Length}",16,mint);
        if(layout.Rooms.Length>1)
        {
            Button(left+side-117,25,44,"−",()=>NextRoomLevel(-1));
            Button(left+side-66,25,48,"+",()=>NextRoomLevel(1));
        }
        Text(sx,84,room.Front+(room.Partition>0?"  /  "+room.Rear:""),18,ivory,sw);
        int rows=Math.Max(1,(int)((h-334)/30));
        listOffset=Math.Clamp(listOffset,0,Math.Max(0,items.Count-rows));
        for(int j=listOffset;j<Math.Min(items.Count,listOffset+rows);j++)
        {
            var piece=items[j];float y=100+30*(j-listOffset);
            var rect=new Rect2(sx,y,sw,28);
            if(piece.Id==chosenItem)panel.DrawRect(rect,new Color("376357"));
            else if(j%2==0)panel.DrawRect(rect,new Color("1B363E"));
            Text(sx+6,y+20,$"{j+1,2}    {piece.Kind}",15,ivory);
            string tag=piece.Handling==Handling.Fixed?"Fixed":piece.Support is {} id?"on "+inventory.Items[id].Kind:$"{piece.Kg:0.##} kg";
            panel.DrawString(font,new(sx,y+20),tag,HorizontalAlignment.Right,sw-7,14,piece.Handling==Handling.Portable?gold:dim);
            arrangeButtons.Add((rect,()=>SelectItem(piece.Id)));
        }
        if(items.Count>rows)Text(sx,h-217,"Scroll for more objects",13,dim);
        if(chosenItem!=null)
        {
            var chosen=inventory.Items[chosenItem];
            Text(sx,h-182,$"{chosen.Kind}    ·    {chosen.Kg:0.##} kg",20,ivory);
            Text(sx,h-154,$"{chosen.Owner}   ·   {chosen.Condition}% condition",14,dim,sw);
            Button(sx,h-130,sw*.50f,"Rotate  R",RotateObject);
            Button(sx+sw*.53f,h-130,sw*.47f,"Cancel",()=>SelectItem(null));
        }
        else
        {
            Text(sx,h-179,inventory.Owner,20,ivory,sw);
            Text(sx,h-150,$"{inventory.Items.Count} objects   ·   {inventory.History.Count} moves",15,mint);
            if(inventory.History.LastOrDefault() is {} last)
            {
                Text(sx,h-121,$"Y{last.Move.Year}   {last.Actor}   ·   {last.Reason}",14,dim,sw);
                Text(sx,h-101,$"{inventory.Items[last.Move.Id].Kind}   ·   {last.Minutes} min",14,dim,sw);
            }
        }
        string hint=arrangeNote;Color shade=mint;
        if(chosenItem!=null)
        {
            var lastMove=inventory.History.LastOrDefault(e=>e.Move.Id==chosenItem || e.Carried.Contains(chosenItem));
            if(lastMove!=null)
                Text(sx,h-76,$"Y{lastMove.Move.Year}   {lastMove.Actor}   ·   {lastMove.Reason}",13,dim,sw);
        }
        if(tracking && chosenItem!=null && planRect.HasPoint(pointer))
        {
            var move=Target(pointer);var check=Proposed(move);
            shade=check.Valid?mint:red;
            var p=check.Position;
            if(p.HalfX==0)
            {
                var q=inventory.Items[chosenItem].Position;
                bool swap=(q.Turns-turns)%2!=0;
                p=q with {X=move.X,Z=move.Z,HalfX=swap?q.HalfZ:q.HalfX,HalfZ=swap?q.HalfX:q.HalfZ};
            }
            var rect=ItemRect(p);
            panel.DrawRect(rect,new Color(shade,.68f));panel.DrawRect(rect,shade,false,3);
            var dir=Vector2.Up.Rotated(-turns*Mathf.Pi*.5f);
            panel.DrawLine(rect.GetCenter(),rect.GetCenter()+dir*14,new Color("15242A"),3);
            int carried=inventory.Items.Values.Count(b=>b.Support==chosenItem);
            string location=check.Support==null?"Floor":"On "+inventory.Items[check.Support].Kind;
            if(carried>0)location+=$"   ·   carrying {carried}";
            if(hint=="")hint=check.Error??$"{location}    ·    {check.Minutes} min";
        }
        Text(sx,h-44,hint==""?"Changes save automatically":hint,15,shade,sw);
        Text(25,h-62,"Blue windows    ·    Green walkway    ·    Dot marks your position",15,dim,left-35);
        Text(25,h-31,chosenItem==null?"Choose an object on the plan or in the list.":"Click to place    ·    R rotate    ·    Right-click to cancel",17,ivory,left-35);
    }
}
