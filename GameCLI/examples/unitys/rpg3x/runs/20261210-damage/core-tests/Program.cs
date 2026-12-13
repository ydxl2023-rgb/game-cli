using Oathx.Battle;
using Oathx.Battle.Maths;
static XActor Unit(int id) { var a=new XActor(id,id); foreach(UnitProperty p in Enum.GetValues<UnitProperty>()) a.AddProperty((int)p,f64.Zero); Set(a,UnitProperty.Hp,100);Set(a,UnitProperty.MaxHp,100);Set(a,UnitProperty.MaxMp,100);Set(a,UnitProperty.Attack,20);Set(a,UnitProperty.HitRate,100); return a; }
static void Set(IActor a,UnitProperty p,int v)=>a.SetPropertyBaseValue((int)p,f64.FromInt(v));
static void Check(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS "+name);}
static BattleDamageResult Hit(IActor a,IActor b,uint seed=1,bool heal=false,bool block=false)=>BattleDamage.Apply(a,b,f64.Zero,f64.Zero,heal,block,new BattleDamageRandom(seed));
var a=Unit(1);var b=Unit(2);Set(b,UnitProperty.Defense,5); Check(Hit(a,b).damage==f64.FromInt(15),"base damage");
a=Unit(1);b=Unit(2);Set(a,UnitProperty.HitRate,0);Check(Hit(a,b).flags==BattleDamageFlags.NoHit,"zero hit chance");
a=Unit(1);b=Unit(2);Set(b,UnitProperty.DodgeRate,100);Check(Hit(a,b).flags==BattleDamageFlags.Dodge,"dodge");
a=Unit(1);b=Unit(2);Set(a,UnitProperty.CriticalRate,100);Check(Hit(a,b).damage==f64.FromInt(40),"critical doubles");
a=Unit(1);b=Unit(2);Set(a,UnitProperty.CriticalStrikeRate,100);Check(Hit(a,b).damage==f64.FromInt(80),"strike quadruples");
a=Unit(1);b=Unit(2);Set(b,UnitProperty.BlockRate,100);Check(Hit(a,b,1,false,true).damage==f64.FromInt(18),"block removes ten percent");
a=Unit(1);b=Unit(2);Set(b,UnitProperty.BlockRate,100);Check(Hit(a,b).damage==f64.FromInt(20),"block needs shield equipment");
a=Unit(1);b=Unit(2);Set(b,UnitProperty.Shield,30);var r=Hit(a,b);Check(r.damage==f64.Zero && b.GetPropertyValue((int)UnitProperty.Shield)==f64.FromInt(10),"shield fully absorbs");Check(a.GetPropertyValue((int)UnitProperty.Hatred)==f64.FromInt(20),"hatred before shield");
a=Unit(1);b=Unit(2);Set(b,UnitProperty.Shield,5);Set(b,UnitProperty.Damage2Mp,1);r=Hit(a,b);Check(r.damage==f64.FromInt(15)&&b.GetPropertyValue((int)UnitProperty.Mp)==f64.FromInt(15),"partial shield and mana gain");
a=Unit(1);b=Unit(2);Set(b,UnitProperty.Hp,5);r=Hit(a,b);Check(r.dead&&r.hpChange==f64.FromInt(-5)&&b.GetPropertyValue((int)UnitProperty.Murderer)==f64.One,"death attribution and actual loss");
a=Unit(1);b=Unit(2);Set(b,UnitProperty.Hp,95);r=Hit(a,b,1,true);Check(r.hpChange==f64.FromInt(5),"healing capped");
a=Unit(1);var building=new BuildingActor(3,2);building.AddProperty((int)UnitProperty.Hp,f64.FromInt(100));building.AddProperty((int)UnitProperty.MaxHp,f64.FromInt(100));Check(Hit(a,building).damage==f64.FromInt(20),"sparse building attributes");
var rng=new BattleDamageRandom(123);rng.Next(0,10000);var restored=new BattleDamageRandom(rng.state);for(int i=0;i<100;i++)Check(rng.Next(0,10000)==restored.Next(0,10000),"checkpoint sequence "+i);
a=Unit(1);b=Unit(2);Set(a,UnitProperty.Attack,50);b.SetPropertyBaseValue((int)UnitProperty.Defense,f64.Ratio(24,10));r=BattleDamage.Apply(a,b,f64.FromInt(10),f64.Zero,false,false,new BattleDamageRandom(1));Check(r.damage==f64.FromInt(52),"50 attack 2.4 defense plus ten percent equals 52");
a=Unit(1);b=Unit(2);a.SetPropertyBaseValue((int)UnitProperty.Attack,f64.Ratio(52,10));Set(b,UnitProperty.Defense,18);Check(Hit(a,b).damage==f64.One,"5.2 attack 18 defense minimum ceil is one");
a=Unit(1);b=Unit(2);Set(a,UnitProperty.Attack,50);b.SetPropertyBaseValue((int)UnitProperty.Defense,f64.Ratio(24,10));Set(a,UnitProperty.IncreaseDmg,20);Set(b,UnitProperty.MitigationDmg,15);r=BattleDamage.Apply(a,b,f64.FromInt(10),f64.Ratio(15,10),false,false,new BattleDamageRandom(1));Check(r.damage==f64.Ratio(565,10),"ceil 47.6 times 1.05 to 50 then floor 1.1 and add 1.5 equals 56.5");
a=Unit(1);b=Unit(2);Set(a,UnitProperty.CriticalRate,100);Set(a,UnitProperty.CriticalStrikeRate,100);rng=new BattleDamageRandom(1);r=BattleDamage.Apply(a,b,f64.Zero,f64.Zero,false,false,rng);var expectedRng=new BattleDamageRandom(1);for(int i=0;i<4;i++)expectedRng.Next(0,10000);Check(r.flags==BattleDamageFlags.Critical && r.damage==f64.FromInt(40) && rng.state==expectedRng.state,"critical excludes strike draw");
for(uint seed=1;seed<=50;seed++)
{
 a=Unit(1);b=Unit(2);Set(a,UnitProperty.Damage,1000);Set(b,UnitProperty.Damage,10);r=Hit(a,b,seed);Check(r.damage>=f64.FromInt(25)&&r.damage<=f64.FromInt(30),"receiver external range seed "+seed);
}
foreach(bool dodge in new[]{false,true})
{
 a=Unit(1);b=Unit(2);Set(b,UnitProperty.Shield,15);Set(b,UnitProperty.Mp,8);Set(a,UnitProperty.Hatred,7);Set(b,UnitProperty.Damage,10);if(dodge)Set(b,UnitProperty.DodgeRate,100);else Set(a,UnitProperty.HitRate,0);
 rng=new BattleDamageRandom(1);expectedRng=new BattleDamageRandom(1);expectedRng.Next(0,10000);if(dodge)expectedRng.Next(0,10000);
 r=BattleDamage.Apply(a,b,f64.Zero,f64.Zero,false,true,rng);
 Check(r.flags==(dodge?BattleDamageFlags.Dodge:BattleDamageFlags.NoHit)&&r.hpChange==f64.Zero&&b.GetPropertyValue((int)UnitProperty.Hp)==f64.FromInt(100)&&b.GetPropertyValue((int)UnitProperty.Shield)==f64.FromInt(15)&&b.GetPropertyValue((int)UnitProperty.Mp)==f64.FromInt(8)&&a.GetPropertyValue((int)UnitProperty.Hatred)==f64.FromInt(7)&&rng.state==expectedRng.state,"miss or dodge leaves resources unchanged and only consumes reached rolls "+dodge);
}
Console.WriteLine("PASS ALL");

