using System.Buffers.Binary;
using System.IO.Compression;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Strata.Simulation.Millennium;

public static class ChronicleReader
{
    public static readonly JsonSerializerOptions Json=new(){Converters={new JsonStringEnumConverter()}};
    public sealed record Detail(Duty Activity,string Place,string Reason);
    public sealed record Book(PersonHistory Life,Detail[] Codes,string[] Calendar);
    public sealed record Interval(int Start,int End,Detail Event);
    public const string Prefix="window.readBook(";
    public static Book Read(string folder,int id)
    {
        var data=File.ReadAllText(Path.Combine(folder,"books",id+".js")).Trim();
        if(!data.StartsWith(Prefix,StringComparison.Ordinal)|| !data.EndsWith(");",StringComparison.Ordinal))
            throw new InvalidDataException("Invalid diary format");
        return JsonSerializer.Deserialize<Book>(data[Prefix.Length..^2],Json)!;
    }
    private static byte[] Expand(string block)
    {
        using var archive=new MemoryStream(Convert.FromBase64String(block));
        using var input=new GZipStream(archive,CompressionMode.Decompress);
        using var raw=new MemoryStream();
        input.CopyTo(raw);
        return raw.ToArray();
    }
    public static List<Interval> Unpack(Book book,int index,int requested,out long count)
    {
        var bytes=Expand(book.Calendar[index]);
        int day=1,minute=0;
        var selected=new List<Interval>();
        count=bytes.Length/4;
        for(int i=0;i<bytes.Length;i+=4)
        {
            int end=BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(i));
            int code=BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(i+2));
            if(end<=minute || end>1440 || code>=book.Codes.Length)throw new InvalidDataException("Bad diary interval");
            if(day==requested)selected.Add(new(minute,end,book.Codes[code]));
            minute=end;
            if(end==1440){day++;minute=0;}
        }
        if(day!=361 || minute!=0)throw new InvalidDataException("Diary has missing days");
        return selected;
    }
    public static string Recall(string path,int id,int year,int day)
    {
        var book=Read(path,id);var person=book.Life;
        var memories=person.Recall(year,day);
        int index=year-person.Years[0].Year;
        var then=person.Years[index];
        if(person.Died==year && day==360)throw new ArgumentOutOfRangeException(nameof(day),"Resident died by the end of this day.");
        return JsonSerializer.Serialize(new{
            resident=person.Id,name=person.Name,age=year-person.Born,year,day,
            house=then.Home,trade=then.Trade,memories,character=then.Character,
            voice=then.Voice,
            today=year-person.Born<3?[]:Unpack(book,index,day,out _)
        },Json);
    }

    public static Speaker At(string path,int id,int year,int day)
    {
        var book=Read(path,id);
        var p=book.Life;
        if(p.Id!=id || p.Died==year && day==360)throw new ArgumentException("Choose a living resident at the end of this day.");
        var memories=p.Recall(year,day).Select(n=>$"Year {n.Year}, day {n.Day} ({n.Source}) {n.Text}").ToArray();
        int i=year-p.Years[0].Year;
        var entry=p.Years[i];
        var character=entry.Character??throw new InvalidDataException("Use the character archive.");
        // Resolve names from the annual co-residence list. Visitors never establish membership.
        var occupants=entry.Household.Where(n=>n!=id).ToHashSet();
        using var register=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(path,"register.json")));
        var others=register.RootElement.GetProperty("people").EnumerateArray()
            .Where(row=>occupants.Contains(row.GetProperty("Id").GetInt32()) &&
                !(day==360 && row.GetProperty("Died") is {ValueKind:JsonValueKind.Number} died && died.GetInt32()==year))
            .Select(row=>row.GetProperty("Name").GetString()!).ToArray();
        var today=Unpack(book,i,day,out _).Where(a=>a.Event.Activity is not (Duty.Sleep or Duty.Returning or Duty.Outbound))
            .Select(a=>$"{a.Event.Activity} at {a.Event.Place} ({a.Event.Reason})").Distinct().ToArray();
        int now=SocialIdentity.At(year,day);
        var contacts=p.Notes.Where(n=>n.Year-p.Born>=3 && n.Other!=null && n.Source==Evidence.Personal &&
            n.Kind is "Visit" or "Guest" or "Shared food" or "Received food")
            .Select(n=>new Encounter($"resident/{n.Other}",SocialIdentity.At(n.Year,n.Day,1150)))
            .Where(n=>n.When<=now && n.When/1440>=now/1440-30).ToArray();
        return new(p.Name,year-p.Born,entry.Trade,"Alderwick",year,day,"end of day",character,p.Temperament,
            memories,today,others){Social=new($"resident/{id}",now,day<360 || i+1<p.Years.Count,contacts)};
    }
}
