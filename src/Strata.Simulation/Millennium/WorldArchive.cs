using System.Collections;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace Strata.Simulation.Millennium;

// Local versioned checkpoints. The root and every field type come from the program,
// never the file. Preserve object identity (roads, institutions and their indices).
public static class WorldArchive
{
    private const string Format="Strata.Millennium/1";
    public static void Save(EmpireHistory world,string file)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
        string temp=file+"."+Guid.NewGuid().ToString("N")+".part";
        try
        {
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.ReadWrite,FileShare.None,131072))
            {
                stream.Position=32;
                using(var zip=new GZipStream(stream,CompressionLevel.Fastest,true))
                using(var writer=new BinaryWriter(zip))
                {
                    writer.Write(Format);
                    writer.Write(typeof(EmpireHistory).Module.ModuleVersionId.ToByteArray());
                    new Graph(writer,null).Visit(typeof(EmpireHistory),world);
                }
                stream.Position=32;
                var digest=SHA256.HashData(stream);
                stream.Position=0;stream.Write(digest);stream.Flush(true);
            }
            File.Move(temp,file,true);
        }
        finally {if(File.Exists(temp))File.Delete(temp);}
    }

    public static EmpireHistory Load(string file)
    {
        using var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read|FileShare.Delete,131072);
        byte[] digest=new byte[32];stream.ReadExactly(digest);
        if(!SHA256.HashData(stream).SequenceEqual(digest))throw new InvalidDataException("Damaged world checkpoint");
        stream.Position=32;
        using var zip=new GZipStream(stream,CompressionMode.Decompress);
        using var reader=new BinaryReader(zip);
        if(reader.ReadString()!=Format || new Guid(reader.ReadBytes(16))!=typeof(EmpireHistory).Module.ModuleVersionId)
            throw new InvalidDataException("Checkpoint requires its original simulation build");
        var result=(EmpireHistory)new Graph(null,reader).Visit(typeof(EmpireHistory),null)!;
        if(result.CompletedYears is <0 or >EmpireHistory.Duration || result.Years.Length!=EmpireHistory.Duration ||
            result.Years.Take(result.CompletedYears).Any(y=>y==null || !y.Balanced) || zip.ReadByte()!=-1)
            throw new InvalidDataException("Invalid census");
        return result;
    }

    private sealed class Graph(BinaryWriter? output,BinaryReader? input)
    {
        private readonly Dictionary<object,int> ids=new(ReferenceEqualityComparer.Instance);
        private readonly List<object> loaded=[];
        private readonly Dictionary<Type,FieldInfo[]> layout=[];
        private readonly Dictionary<Type,Func<Array,bool>> buffers=[];
        private bool Transfer<T>(Array values) where T:struct
        {
            if(RuntimeHelpers.IsReferenceOrContainsReferences<T>())return false;
            var bytes=MemoryMarshal.AsBytes(((T[])values).AsSpan());
            if(output!=null)output.Write(bytes);else input!.BaseStream.ReadExactly(bytes);
            return true;
        }
        private int Length(int count)
        {
            if(output!=null){output.Write(count);return count;}
            int n=input!.ReadInt32();
            return n is >=0 and <=10000000?n:throw new InvalidDataException("Invalid checkpoint length");
        }
        public object? Visit(Type type,object? value)
        {
            var w=output;var r=input!;
            if(type==typeof(int)){if(w==null)return r.ReadInt32();w.Write((int)value!);return value;}
            if(type==typeof(bool)){if(w==null)return r.ReadBoolean();w.Write((bool)value!);return value;}
            if(type==typeof(float)){if(w==null)return r.ReadSingle();w.Write((float)value!);return value;}
            if(type==typeof(double)){if(w==null)return r.ReadDouble();w.Write((double)value!);return value;}
            if(type==typeof(long)){if(w==null)return r.ReadInt64();w.Write((long)value!);return value;}
            if(type==typeof(byte)){if(w==null)return r.ReadByte();w.Write((byte)value!);return value;}
            if(type==typeof(ushort)){if(w==null)return r.ReadUInt16();w.Write((ushort)value!);return value;}
            if(type.IsEnum){if(w==null)return Enum.ToObject(type,r.ReadInt32());w.Write(Convert.ToInt32(value));return value;}
            if(type.IsPrimitive)throw new NotSupportedException(type.Name);
            if(!type.IsValueType)
            {
                if(w!=null)
                {
                    if(value==null){w.Write(0);return null;}
                    if(ids.TryGetValue(value,out int old)){w.Write(old);return value;}
                    ids.Add(value,ids.Count+1);w.Write(-1);
                }
                else
                {
                    int id=r.ReadInt32();
                    if(id==0)return null;
                    if(id!=-1)
                    {
                        if(id<1 || id>loaded.Count || loaded[id-1].GetType()!=type)throw new InvalidDataException("Invalid reference");
                        return loaded[id-1];
                    }
                }
            }
            if(type==typeof(string))
            {
                if(w==null){value=r.ReadString();loaded.Add(value);}else w.Write((string)value!);
                return value;
            }
            if(type.IsArray)
            {
                var element=type.GetElementType()!;
                int n=Length(value is Array from?from.Length:0);
                var array=(Array?)value??Array.CreateInstance(element,n);
                if(w==null)loaded.Add(array);
                if(element.IsValueType)
                {
                    if(!buffers.TryGetValue(element,out var copy))
                        buffers[element]=copy=typeof(Graph).GetMethod(nameof(Transfer),BindingFlags.NonPublic|BindingFlags.Instance)!
                            .MakeGenericMethod(element).CreateDelegate<Func<Array,bool>>(this);
                    if(copy(array))return array;
                }
                for(int i=0;i<n;i++)
                {
                    if(w!=null)Visit(element,array.GetValue(i));else array.SetValue(Visit(element,null),i);
                }
                return array;
            }
            if(type.IsGenericType && !type.IsValueType)
            {
                var args=type.GetGenericArguments();
                var kind=type.GetGenericTypeDefinition();
                if(kind!=typeof(List<>) && kind!=typeof(Dictionary<,>) && kind!=typeof(HashSet<>) && kind!=typeof(Queue<>))
                    throw new NotSupportedException(type.Name);
                if(w!=null)
                {
                    Length((int)type.GetProperty("Count")!.GetValue(value)!);
                    if(value is IDictionary dictionary)
                        foreach(DictionaryEntry e in dictionary){Visit(args[0],e.Key);Visit(args[1],e.Value);}
                    else foreach(var item in (IEnumerable)value!)Visit(args[0],item);
                }
                else
                {
                    int n=Length(0);
                    value=Activator.CreateInstance(type)!;loaded.Add(value);
                    var add=type.GetMethod(kind==typeof(Queue<>)?"Enqueue":"Add",args)!;
                    for(int i=0;i<n;i++)
                    {
                        var a=Visit(args[0],null);
                        if(value is IList list)list.Add(a);
                        else if(value is IDictionary dict)dict.Add(a!,Visit(args[1],null));
                        else add.Invoke(value,[a]);
                    }
                }
                return value;
            }
            if(type.Assembly!=typeof(EmpireHistory).Assembly && type!=typeof(System.Numerics.Vector2) &&
                !(type.IsValueType && type.Name.StartsWith("ValueTuple",StringComparison.Ordinal)))
                throw new NotSupportedException(type.FullName);
            if(w==null)
            {
                value=RuntimeHelpers.GetUninitializedObject(type);
                if(!type.IsValueType)loaded.Add(value);
            }
            if(!layout.TryGetValue(type,out var fields))
                layout[type]=fields=type.GetFields(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic);
            foreach(var field in fields)
            {
                if(w!=null)Visit(field.FieldType,field.GetValue(value));
                else field.SetValue(value,Visit(field.FieldType,null));
            }
            return value;
        }
    }
}
