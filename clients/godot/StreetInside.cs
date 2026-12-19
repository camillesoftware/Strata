using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Strata.Simulation.Millennium;

internal partial class StreetWorld
{
    private Lot? inside;
    private HousePlan layout=null!;
    private Node3D rooms=null!;
    private Vector3 originFloor;
    private Vector2 feet;
    private float altitude;
    private int storey;
    private int stair=-1;
    private int visitAddress;
    private bool showJournal;
    private int journalPage;
    private void Journal()
    {
        if(occupants==null)return;
        journalPage=showJournal?journalPage+1:0;
        showJournal=journalPage*9<occupants.Deeds.Length;
        FloorButtons();
        hud.QueueRedraw();
    }
    private void CurrentFamily()
    {
        visitingFamily=null;
        if(occupants==null)return;
        if(life!=null && inside is {} current)
        {
            visitingFamily=life.Homes.FirstOrDefault(h=>h.Title.Plot==occupants.Plot && h.Title.Number==occupants.Number);
            if(visitingFamily==null)
            {
                var extra=new DailyLife(plan,[(current.Door,occupants)],residentYear,outlooks);
                extra.AdvanceTo(SurveyDay);visitingFamily=extra.Homes[0];
            }
        }
    }
    private Property? occupants;
    private Button doorButton=null!,nextButton=null!,journalButton=null!,visitButton=null!;
    private string residentLabel="";
    private float clock=10;
    internal void OpenWorkshop()
    {
        VisitWorkshop();
        if(inside==null)return;
        pitch=-.16f;yaw-=.56f;SetEye();TickPeople(0);
        GD.Print($"INTERIOR_READY {layout.Rooms.Length} floors, {layout.Stairs.Length} flights");
    }
    private readonly List<Walker> household=[];
    private void VisitWorkshop()
    {
        if(inside!=null)ExitHouse();
        var target=homeLots.OrderByDescending(l=>l.Floors>1 && l.Depth>2.8f && l.Door.Last>l.Door.First)
            .ThenByDescending(l=>properties[l.Door].Trade==Occupation.Weaver)
            .ThenByDescending(l=>Math.Min(9,properties[l.Door].Deeds.Length))
            .ThenByDescending(l=>l.Width).FirstOrDefault();
        if(target.Width==0)return;
        ShowDetails(target);DoorAction();
    }
    private Vector3 IndoorPoint(float x,float h,float z)
    {
        var lot=inside!.Value;
        return originFloor+Flat(lot.Right)*x+Vector3.Up*h-Flat(lot.Front)*z;
    }
    private void RebuildHost(Lot lot)
    {
        var cell=Area(CellAt(lot.At));
        cell.Geometry?.QueueFree();cell.Geometry=null;
        pending=true;Stream(true);
    }
    private void DoorAction()
    {
        if(inside!=null){ExitHouse();return;}
        if(inspected==null)InspectNearest();
        if(inspected is not {} lot || !layouts.TryGetValue(lot.Door,out var drawing))return;
        EnterRoom(lot,drawing,lot.Door.First);
    }
    private void EnterRoom(Lot lot,HousePlan drawing,int address)
    {
        ResetControls();ShowDetails(null);
        layout=drawing;
        inside=lot;visitAddress=address;
        occupants=properties.GetValueOrDefault(lot.Door);
        if(lot.Door.Home && address!=lot.Door.First)
        {
            occupants=Lookup(lot.Door.Plot,address);
            layout=HouseholdLayout(lot,occupants);
        }
        LoadInventory(lot);
        var point=lot.Threshold;
        float top=Height(point);
        for(int side=-1;side<=1;side+=2)
        foreach(float z in new[]{0f,drawing.Depth})
            top=Math.Max(top,Height(point+lot.Right*side*drawing.Width*.5f-lot.Front*z));
        originFloor=Flat(point-lot.Front*.075f)+Vector3.Up*(top+.18f);
        position=point;RebuildHost(lot);
        rooms=new Node3D();AddChild(rooms);
        Furnish();
        FurnishArt(lot);
        ResetVisitors();
        feet=new(0,.56f);altitude=0;storey=0;stair=-1;
        pitch=-.19f;yaw=MathF.Atan2(lot.Front.X,lot.Front.Y);
        rain.Visible=false;
        doorButton.Visible=true;doorButton.Text="Exit  ·  F";
        nextButton.Visible=lot.Door.Home && lot.Door.First<lot.Door.Last;
        journalButton.Visible=lot.Door.Home;
        inspectButton.Visible=hourButton.Visible=rainButton.Visible=visitButton.Visible=false;
        SetEye();TickPeople(0);
    }
    private void NextHousehold()
    {
        if(inside is not {} lot || !lot.Door.Home)return;
        visitAddress=visitAddress==lot.Door.Last?lot.Door.First:visitAddress+1;
        occupants=visitAddress==lot.Door.First?properties[lot.Door]:Lookup(lot.Door.Plot,visitAddress);
        layout=HouseholdLayout(lot,occupants);
        LoadInventory(lot);
        rooms.QueueFree();rooms=new Node3D();AddChild(rooms);Furnish();
        feet=new(0,.56f);altitude=storey=0;stair=-1;
        position=lot.Threshold-lot.Front*feet.Y;
        yaw=MathF.Atan2(lot.Front.X,lot.Front.Y);
        ResetControls();ResetVisitors();SetEye();TickPeople(0);
    }
    private void ExitHouse()
    {
        if(inside is not {} lot)return;
        CloseArrangement();inventory=null;
        inside=null;rooms.QueueFree();
        LeaveArtRoom();
        foreach(var visitor in household)visitor.Body.QueueFree();
        household.Clear();occupants=null;ResetControls();
        var threshold=lot.Threshold+lot.Front*.91f;
        position=Clear(threshold)?threshold:NearestOpen(V(lot.Door.Gate));
        RebuildHost(lot);
        yaw=MathF.Atan2(lot.Front.X,lot.Front.Y);pitch=.07f;
        doorButton.Visible=false;inspectButton.Visible=hourButton.Visible=rainButton.Visible=true;
        nextButton.Visible=journalButton.Visible=false;visitButton.Visible=true;rain.Visible=raining;
        SetEye();TickPeople(0);
    }
    private bool IndoorStep(Vector2 q)
    {
        if(q.Y<.16f && q.Y<feet.Y && storey==0 && stair<0 && Math.Abs(q.X)<.38f){ExitHouse();return true;}
        if(stair>=0)
        {
            var flight=layout.Stairs[stair];
            // Slide along the rail instead of rejecting the forward component
            // of a diagonal step. A turn on the flight can reverse the climb.
            float lane=flight.Half-.14f;
            q.X=Math.Clamp(q.X,flight.X-lane,flight.X+lane);
            feet=q;
            float t=Math.Clamp((q.Y-flight.Start)/(flight.End-flight.Start),0,1);
            altitude=(flight.Level+t)*layout.Floor;
            if(t<=0 || t>=1){storey=flight.Level+(t>=1?1:0);stair=-1;}
            return true;
        }
        foreach(var s in layout.Stairs)
        {
            if(!s.Serves(storey) || q.Y<=s.Start || q.Y>=s.End || Math.Abs(q.X-s.X)>s.Half+.13f)continue;
            if(Math.Abs(q.X-s.X)>s.Half || (storey==s.Level?feet.Y>s.Start:feet.Y<s.End))return false;
            stair=s.Level;
            return IndoorStep(q);
        }
        if(!layout.Free(q.X,q.Y,storey))return false;
        feet=q;return true;
    }
    private void MoveIndoors(Vector2 delta)
    {
        var lot=inside!.Value;
        var local=new Vector2(delta.Dot(lot.Right),-delta.Dot(lot.Front));
        int steps=Math.Max(1,(int)Math.Ceiling(delta.Length()/.09f));
        local/=steps;
        for(int i=0;i<steps && inside!=null;i++)
        {
            if(IndoorStep(feet+local))continue;
            if(Math.Abs(local.X)>.00001f)IndoorStep(feet+new Vector2(local.X,0));
            if(inside!=null && Math.Abs(local.Y)>.00001f)IndoorStep(feet+new Vector2(0,local.Y));
        }
        if(inside!=null)position=lot.Threshold+lot.Right*feet.X-lot.Front*feet.Y;
    }
    private void ResetVisitors()
    {
        CurrentFamily();
        showJournal=false;
        foreach(var visitor in household)visitor.Body.QueueFree();
        household.Clear();
        if(occupants==null)return;
        foreach(var member in occupants.Residents)
        {
            var visitor=new Walker{Member=member};
            Dress(visitor,new Random(unchecked(occupants.Number*117+member.Born*23+household.Count)));
            int age=plan.Year-member.Born;
            if(age<16)visitor.Body.Scale*=Math.Clamp(.43f+age*.036f,.45f,.95f);
            household.Add(visitor);
        }
    }
    private void HouseholdDay(float dt)
    {
        if(occupants==null){residentLabel="";return;}
        for(int i=0;i<household.Count;i++)
        {
            var w=household[i];var member=occupants.Residents[i];
            int age=plan.Year-member.Born;
            var episode=visitingFamily?.Members[i].At(Minute);
            string activity=episode?.Action switch {
                Duty.Sleep=>"Sleeping",Duty.Breakfast or Duty.Supper=>"Eating",
                Duty.Work or Duty.Apprentice or Duty.Repair=>member.Job.ToString(),
                null=>member.Activity(plan.Year,(int)clock),_=>episode.Label};
            if(i==0)residentLabel=$"{member.Name}  ·  {age}  ·  {episode?.Label??activity}   {(int)clock:00}:{(int)(clock%1*60):00}";
            bool working=activity==member.Job.ToString();
            bool away=working && (member.Job is Occupation.Carrier or Occupation.Labourer || member.Job!=occupants.Trade ||
                i!=0 && member.Shift==0);
            if(episode!=null)away=episode.Trip!=null;
            bool sleeping=activity=="Sleeping";
            var item=sleeping?layout.Contents.Where(q=>q.Kind==Fitting.Bed).Skip(i).FirstOrDefault():
                layout.Contents.FirstOrDefault(q=>activity=="Eating"?q.Kind==Fitting.Table:
                q.Level==0 && q.Kind is not (Fitting.Crate or Fitting.Hearth));
            float lane=(i%2==0?-1:1)*Math.Min(.35f,layout.Width*.12f);
            float z=Math.Clamp(item.HalfZ==0?layout.Depth*.54f:item.Z,.55f,layout.Depth-.55f);
            bool eating=activity=="Eating" && item.Kind==Fitting.Table;
            if(!working && !sleeping && !eating)z=.6f+(.5f+.47f*MathF.Sin(clock*2+i*3))*(layout.Depth-1.2f);
            z=Math.Clamp(z+i*.34f,.48f,layout.Depth-.48f);
            if((working && i==0 || eating) && item.HalfX>0)
            {
                if(eating)z=item.Z+Math.Clamp((i-1)*.34f,-item.HalfZ,item.HalfZ);
                float desk=item.X-MathF.CopySign(item.HalfX+.41f,item.X);
                if(layout.Free(desk,z,item.Level))lane=desk;
            }
            else if(working)z=layout.Depth-.65f-i*.4f;
            if(sleeping && item.HalfZ==0){w.Body.Visible=false;continue;}
            if(!sleeping && (!layout.Free(lane,z,item.Level) || layout.Stairs.Any(s=>s.Serves(item.Level) &&
                s.X*lane>0 && (z<s.Start+.2f || z>s.End-.2f))))
            {
                lane=0;z=layout.Depth*.5f;
            }
            var at=IndoorPoint(lane,item.Level*layout.Floor+.045f,z);
            w.Body.Visible=!away && at.DistanceSquaredTo(eye.Position-Vector3.Up*1.6f)>.52f;
            if(!w.Body.Visible)continue;
            var face=inside!.Value.Right*(item.X<0?-1:1);
            w.Body.Position=at;
            w.Body.Rotation=new(0,MathF.Atan2(-face.X,-face.Y),0);
            if(sleeping && item.HalfZ>0)
            {
                float turn=item.Turns*MathF.PI*.5f;
                w.Body.Position=IndoorPoint(item.X-.73f*MathF.Sin(turn),item.Level*layout.Floor+.68f,item.Z+.73f*MathF.Cos(turn));
                w.Body.Rotation=new(-MathF.PI*.5f,MathF.Atan2(inside.Value.Front.X,inside.Value.Front.Y)-turn,0);
            }
            float motion=MathF.Sin(clock*78+i);
            for(int j=0;j<4;j++)
                w.Limbs[j].Rotation=new(sleeping?0:working?j<2?0:.73f+motion*.42f:
                    motion*.24f*(j%2==0?1:-1),0,0);
        }
    }
}
