using System;
using Godot;
using Strata.Simulation.Millennium;

internal partial class EmpireCanvas
{
    private readonly CongregationView meetings=new();
    internal CongregationView Community()=>History.Congregations(City,Date,meetings);
    private string Coverage(int i)
    {
        if(View.People[i]==0)return "B5A37A";
        float share=meetings.Unserved[i]/(float)View.People[i];
        return share<.1f?"357661":share<.35f?"84A769":share<.65f?"D79C49":"A24432";
    }
    private void MeetingHouses(int i)
    {
        int active=meetings.Staffed[i];
        if(active==0 || MapZoom<1.25f)return;
        var poly=outlines[i];
        for(int k=0;k<Math.Min(6,active);k++)
        {
            var p=junctions[i].Lerp(poly[(k*poly.Length/Math.Min(6,active)+i)%poly.Length],.6f);
            RoofAt(p,new(3.9f,0),new(0,2.1f),1.7f,"39475A",true);
            Stroke(p,p-Vector2.Down*5,"FEF1CD",1.9f);
            Dot(p-Vector2.Down*5,1.15f,"DEAB51");
        }
    }
}

public partial class SurveyView
{
    private string CommunityReport()
    {
        var v=em.Community();
        var c=em.History.Years[em.Date-1].Cities[em.City];
        if(em.History.Society?.Faith==Worship.Civic)
            return "Civic life has no established religious network. Community meetings outside that system are unrecorded.";
        return $"LOCAL CONGREGATIONS\nEstimated venues   {v.Venues:N0}\nStaffed   {v.Serving:N0}\nDormant   {v.Venues-v.Serving:N0}\nOpened this year   {v.Opened:N0}\nRetired to date   {v.Retired:N0}\nTeaching and relief teams   {v.StaffLimit:N0}\nBeyond local capacity   {v.Outside:N0}\n\nMajor foundations   {c.Shrines:N0}\n\nA foundation can host local groups. These counts overlap. The estimate uses district occupancy and the existing relief and school budgets.";
    }
    private string LocalStory(int plot)
    {
        if(em.History.Society==null || em.Layer!=5)return "";
        var v=em.Community();
        return $"\nLocal groups   {v.Staffed[plot]} of {v.Halls[plot]} active\nOutside capacity   {v.Unserved[plot]:N0}"+
            (v.Founded[plot]==0?"":$"\nFirst local venue   Y{v.Founded[plot]}");
    }
}
