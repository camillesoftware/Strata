using System.Numerics;
using static Strata.Simulation.Millennium.Origin;

namespace Strata.Simulation.Millennium;

// Fictional appearance markers. One bit per locus in each of two inherited copies.
public readonly record struct HumanGenome(int Maternal,int Paternal)
{
    public const int Loci=24;
    private const int Mask=(1<<Loci)-1;

    // Interpolate four neighbouring samples so that crossing a grid line does
    // not change the distribution abruptly. The two scales use different keys.
    private static double Field(int key,double x,double y)
    {
        int left=(int)Math.Floor(x),top=(int)Math.Floor(y);
        double Row(int j)
        {
            int row=Hash(key,j);
            return (Hash(row,left)*(1-(x-left))+Hash(row,left+1)*(x-left))/int.MaxValue;
        }
        return Row(top)*(1-(y-top))+Row(top+1)*(y-top);
    }

    public static HumanGenome Founder(int seed,int identity,ImperialSite city,Vector2 ward)
    {
        int local=Hash(Hash(seed,city.X),city.Y);
        int a=0,b=0,person=Hash(local,identity);
        for(int i=0;i<Loci;i++)
        {
            double region=Field(Hash(seed,i),city.X/320d,city.Y/320d);
            double neighbourhood=Field(Hash(local,i),ward.X/380d,ward.Y/380d);
            double threshold=(.05+.65*region+.25*neighbourhood)*int.MaxValue;
            if(Hash(person,2*i)<threshold)a|=1<<i;
            if(Hash(person,2*i+1)<threshold)b|=1<<i;
        }
        return new(a,b);
    }

    private int Pass(int choose)=>(Maternal&choose | Paternal&~choose)&Mask;
    public static HumanGenome Child(int seed,int identity,HumanGenome mother,HumanGenome father)
    {
        int key=Hash(seed,identity);
        return new(mother.Pass(Hash(key,50)),father.Pass(Hash(key,51)));
    }

    private int Score(int shift)=>BitOperations.PopCount((uint)(Maternal>>shift)&255)
        +BitOperations.PopCount((uint)(Paternal>>shift)&255);
    public string Appearance
    {
        get
        {
            string eyes=Score(0) switch {<=5=>"Blue",<=7=>"Green",<=9=>"Hazel",_=>"Brown"};
            string shade=Score(8) switch {<=5=>"fair",<=7=>"auburn",<=9=>"brown",_=>"black"};
            string texture=Score(16) switch {<=6=>"straight",<=9=>"wavy",_=>"curly"};
            return $"{eyes} eyes · {texture} {shade} hair";
        }
    }
}
