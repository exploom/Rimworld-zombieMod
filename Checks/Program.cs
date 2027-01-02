using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Nightwatch;

int assertions=0;
void Check(bool ok, string what)
{
    if(!ok) throw new Exception(what);
    assertions++;
}
int Wave(int night,int count=0,float wealth=20000) => Rules.Wave(night,3,100,count,1,wealth);
foreach(var (gun,range) in new[]{
    ("Gun_Autopistol",16),("Gun_Revolver",16),("Gun_AssaultRifle",28),
    ("Gun_PumpShotgun",40),("Bow_Short",8),("Weapon_GrenadeFrag",0),
    ("Gun_MiniTurret",40),("Gun_TurretFoam",0),("Gun_AutocannonTurret",int.MaxValue),
    ("Gun_TurretSniper",int.MaxValue),("Artillery_Mortar",int.MaxValue),
    ("Gun_Minigun",int.MaxValue),("OtherMod_CustomGun",28)})
    Check(Rules.WeaponRange(gun,gun.Contains("Turret"))==range,"sound range "+gun);
Check(Rules.WeaponRange("OtherMod_CustomGun",true)==40,"unknown turret");
Check(Rules.Deadline(12,.25f,false)==.25f && Rules.Deadline(12,.25f,true)==12 &&
    Rules.Deadline(.1f,1,false)==.1f,"urgent treatment order");
foreach(var (mode,range,watts,seconds) in new[]{(0,20,100,30),(1,40,300,60),(2,int.MaxValue,1000,180)})
    Check(Rules.DecoyRange(mode)==range && Rules.DecoyWatts(mode)==watts &&
        Rules.DecoyCooldown(mode)==seconds*60,"decoy settings "+mode);
Check(Wave(3)==8 && Wave(7)==34,"starting horde sizes");
foreach(var (night,rate) in new[]{(2,0),(3,2),(7,2),(8,5),(14,5),(15,10),(22,10),(1000,10)})
{
    Check(Enumerable.Range(0,100).Count(i=>Rules.WaveArmor(night,i,50)!=null)==rate,"armor chance "+night);
}
Check(Rules.WaveArmor(7,1,99)=="Apparel_SimpleHelmet" && Rules.WaveArmor(8,4,99)=="Apparel_FlakVest"
    && Rules.WaveArmor(15,9,99)=="Apparel_AdvancedHelmet","armor tiers");
Check(Wave(3,0,160000)==12 && Wave(7,0,300000)==68,"wealth progression");
Check(Wave(7,0,900000)==68 && Wave(7,96,900000)==4,"wealth ceiling and cap");
Check(Rules.Toughness(0)==.5f && Rules.Toughness(160000)==.625f && Rules.Toughness(900000)==.75f,"toughness");
Check(Wave(1)==0 && Wave(2)==0 && Wave(3)>0,"grace");
Check(Wave(3)<Wave(4) && Wave(4)<Wave(5) && Wave(5)<Wave(6),"escalation");
int Late(int people,float assets,int cap=1500,int existing=0) => Rules.Wave(91,people,cap,existing,1,assets);
Check(Late(10,300000,Rules.DefaultLimit)==500 && Late(10,300000,100,80)==20,"late cap and sleepers");
Check(Late(4,300000)<Late(10,300000) && Late(10,160000)<Late(10,300000),"adaptive losses");
Check(Late(4,300000)==341 && Late(10,300000)==502,"night 91 guide examples");
Check(Rules.Wave(175,35,Rules.MaxLimit,0,1,300000)==1500,"maximum horde reachable");
Check(Rules.Mutants.Concat(Rules.Bosses).Distinct().Count()==20,"20 kinds");
Check(Rules.SunFactor(false)==0.5f && Rules.SunFactor(true)==0.875f,"daylight penalties");
Check(Rules.Survived(3,3,-1,1) && Rules.Survived(7,7,6,1) && !Rules.Survived(7,7,6,0) &&
    !Rules.Survived(7,7,7,1) && !Rules.Survived(3,-1,2,1) &&
    !Rules.Survived(2,2,-1,1) && !Rules.Survived(8,8,7,1),"survival reward boundaries");
foreach(int night in new[]{7,14,21,91})
    Check(Enumerable.Range(0,100).Count(i=>Rules.BossRoll(night,3,1,false,i))==(night==7?100:30),"boss chance "+night);
Check(!Rules.BossRoll(6,3,30,false,0) && !Rules.BossRoll(7,0,30,false,0)
    && !Rules.BossRoll(14,3,30,true,0) && !Rules.BossRoll(14,3,0,false,0)
    && !Rules.BossRoll(7,3,0,true,0) && !Rules.BossRoll(7,0,0,false,0),"boss exclusions");
foreach(int present in new[]{495,499,500,501,1500})
{
    bool first=Rules.BossRoll(7,3,0,false,99);
    Check(first && Rules.ArrivalRoom(500,present,first)==Math.Max(1,500-present),"reserved first boss");
    Check(Rules.ArrivalRoom(500,present,false)==Math.Max(0,500-present),"no bonus slots for escorts");
}
for(int n=7;n<=700;n+=7)
{
    Check(Rules.Horde(n) && !Rules.Rest(n),"weekly");
    Check(Wave(n+1)==0 && Wave(n+2)>0,"recovery");
    Check(Wave(n,99)==1 && Wave(n,100)==0 && Wave(n,101)==0,"cap");
}
Check(Rules.Night(20)&&Rules.Night(5)&&!Rules.Night(6)&&!Rules.Night(19),"clock");
foreach(bool horde in new[]{false,true})
{
    var frequencies=Enumerable.Range(0,100).GroupBy(x=>Rules.RewardTier(horde,x)).Select(g=>g.Count());
    Check(frequencies.SequenceEqual(horde ? new[]{5,20,40,25,10} : new[]{30,40,20,8,2}),"reward odds");
}
Check(Rules.RewardTiers(false,(min,max)=>min).SequenceEqual(new[]{0,0,0}),"regular low roll");
Check(Rules.RewardTiers(true,(min,max)=>min).SequenceEqual(new[]{0,0,0,2}),"horde minimum");
var rollsForHorde=new Queue<int>(new[]{65,0,0,0});
Check(Rules.RewardTiers(true,(min,max)=>rollsForHorde.Dequeue()).SequenceEqual(new[]{3,0,0,0}),"one high roll is enough");
Check(Rules.NextHorde(0)==7 && Rules.NextHorde(6)==7 && Rules.NextHorde(7)==14,"upcoming horde");
Check(Rules.UntilHorde(6,19*Rules.Hour)==Rules.Hour && Rules.UntilHorde(6,20*Rules.Hour)==Rules.Day &&
      Rules.UntilHorde(7,6*Rules.Hour)==6*Rules.Day+14*Rules.Hour,"dusk countdown");
Check(Rules.Infection(1,0)==0 && Rules.Infection(.5f,50)==.25f && Rules.Infection(.1f,100)==.1f,"bite difficulty");
Check(Rules.Approach(0,0,250,180)=="southwest corner","southwest");
Check(Rules.Approach(237,0,250,180)=="southeast corner","southeast");
Check(Rules.Approach(12,179,250,180)=="northwest corner","northwest");
Check(Rules.Approach(249,167,250,180)=="northeast corner","northeast");
Check(Rules.Approach(0,13,250,180)=="west edge","west fallback");
Check(Rules.Approach(249,166,250,180)=="east edge","east fallback");
Check(Rules.Approach(236,0,250,180)=="south edge","south fallback");
Check(Rules.Approach(13,179,250,180)=="north edge","north fallback");
Check(Rules.Course==120000 && Rules.LocalWindow==15000 && Rules.Rate(0)==1 && Rules.Rate(1)>0 && Rules.Rate(1)<1,"fever");
Check(Rules.AnimalCourse==15000,"animal fever");
Check(Rules.BeastDamage(.95f,8f)*3<Rules.BeastDamage(.95f,1.5f),"thrumbo versus cow");
Check(Rules.BeastDamage(.95f,.65f)>Rules.BeastDamage(.95f,1.5f),"fragile boomalope");
Check(Rules.BeastDamage(.48f,1000f)==.2f && Rules.BeastDamage(.48f,0)==1.65f,"modded animal health bounds");
Check(Rules.BeastSpeedOffset(3f,1f)<0 && Rules.BeastSpeedOffset(3f,6f)>0 &&
    Rules.BeastSpeedOffset(4f,500f)==1.2f,"animal speed inheritance");
Check(Rules.BeastArmor(0)==0 && Rules.BeastArmor(.5f)==.375f && Rules.BeastArmor(4f)==.65f,"animal armor");
Check(Rules.BoomRadius(0)==1.9f && Rules.BoomRadius(1)==2.9f && Rules.BoomRadius(2)==4.9f,"boomalope ages");
Check(Rules.AnimalInfectionChance("Thrumbo",8)==.15f && Rules.AnimalInfectionChance("AlphaThrumbo",12)==.10f,
    "thrumbo resistance");
Check(Rules.AnimalInfectionChance("Elephant",3.6f)==.5f && Rules.AnimalInfectionChance("ExampleMod_Heavy",3)==.5f,
    "large animal resistance");
Check(Rules.AnimalInfectionChance("Megaspider",2.5f)==.75f && Rules.AnimalInfectionChance("Cow",1.5f)==1 &&
    Rules.AnimalInfectionChance("Husky",1)==1,"infection thresholds");
foreach(int chance in new[]{0,1,3,10})
{
    var rolls=Enumerable.Range(0,100*Rules.Slots).Select(i=>Rules.ArrivalKind(chance,i)).ToList();
    Check(rolls.Count(k=>k=="Risen")==Rules.Slots*(100-chance),"ordinary share");
    foreach(string kind in Rules.Common) Check(rolls.Count(k=>k==kind)==chance*24,"common "+kind);
    foreach(string kind in Rules.Rare) Check(rolls.Count(k=>k==kind)==chance*11,"rare "+kind);
}
Check(Rules.RescueInTime(Rules.Course,Rules.Hour*30)&&!Rules.RescueInTime(Rules.Course,Rules.Hour*46),"rescue");
var root="Nightwatch/1.7";
var defs=Directory.EnumerateFiles(root+"/Defs","*.xml").SelectMany(f=>XDocument.Load(f).Root.Elements()).ToArray();
foreach(var group in defs.GroupBy(d=>d.Name+"."+(string)d.Element("defName"))) Check(group.Count()==1,"duplicate "+group.Key);
Check(defs.Count(d=>d.Name=="SitePartDef")==8,"7 sites plus emergency");
var radio=defs.Single(d=>d.Name=="ThingDef" && (string)d.Element("defName")=="NW_Transmitter");
Check((string)radio.Element("thingClass")=="Nightwatch.Transmitter" &&
    (string)radio.Element("tickerType")=="Normal" && radio.Element("designationCategory")==null,"site transmitter");
Check(defs.Any(d=>d.Name=="JobDef" && (string)d.Element("defName")=="NW_Transmit" &&
    (string)d.Element("driverClass")=="Nightwatch.StartTransmission"),"radio activation job");
var security=defs.Where(d=>d.Name=="ThingDef" && d.Element("defName")!=null &&
    (d.Element("designationCategory")?.Value=="Security" || (string)d.Attribute("ParentName")=="NW_SurfaceDefense"))
    .ToDictionary(d=>d.Element("defName").Value);
var stages=new Dictionary<string,string>{
    [""]="Palisade Spikes Board Alarm Flare Snare Decoy", ["Stonecutting"]="Wall",
    ["Smithing"]="Wire Security Tower Trench", ["Autodoors"]="Blast",
    ["MicroelectronicsBasics"]="Fence Piston Motion UV", ["NW_Mechanical"]="Shutter Retractable",
    ["NW_Automation"]="Console"
};
Check(security.Count==20,"20 security structures");
var rattle=defs.Single(d=>d.Name=="ThingDef" && (string)d.Element("defName")=="NW_Rattle");
var stock=defs.Single(d=>(string)d.Element("defName")=="NW_Rattles");
Check(stock.Element("thingDefs").Value=="NW_Rattle" && (int)stock.Element("max")==5,"decoy stock");
Check((int)rattle.Element("costList").Element("Steel")==3 && rattle.Descendants("recipeUsers")
    .Elements().Select(d=>d.Value).SequenceEqual(new[]{"CraftingSpot","TableMachining"}),"decoy recipe");
Check(File.ReadAllBytes(root+"/Sounds/Nightwatch/Rattle.wav").AsSpan(0,4).SequenceEqual("RIFF"u8),"decoy sound");
foreach(var stage in stages)
    foreach(var name in stage.Value.Split(' '))
        Check((security["NW_"+name].Element("researchPrerequisites")?.Value??"")==stage.Key,"unlock "+name);
foreach(var (name,prereq,cost) in new[]{("Mechanical","Smithing",600),("Automation","MicroelectronicsBasics",1200)})
{
    var project=defs.Single(x=>x.Name=="ResearchProjectDef" && (string)x.Element("defName")=="NW_"+name);
    Check(project.Element("prerequisites").Value==prereq && (int)project.Element("baseCost")==cost,"project "+name);
    Check((float)project.Element("researchViewY") is >=0f and <=6.5f,"research placement "+name);
}
foreach(var mode in Enum.GetValues<TrapTargets>())
{
    Check(Rules.TrapHits(mode,true,false),"undead");
    Check(Rules.TrapHits(mode,false,true)==(mode!=TrapTargets.Zombies),"hostile filter");
    Check(Rules.TrapHits(mode,false,false)==(mode==TrapTargets.Everyone),"friendly fire");
}
foreach(bool filter in new[]{true,false})
    Check(!Rules.Detects(filter,false,false) && Rules.Detects(filter,true,false) &&
          Rules.Detects(filter,false,true)==filter,"sensor filter");
foreach(var mode in Enum.GetValues<GateMode>())
{
    Check(!Rules.AutoClose(mode,true,true,false) && !Rules.AutoClose(mode,true,false,true),"override and obstruction");
    Check(Rules.AutoClose(mode,false,false,false)==(mode==GateMode.Automatic),"unconfirmed alarm");
    Check(Rules.AutoClose(mode,true,false,false)==(mode!=GateMode.Manual),"confirmed alarm");
}
foreach(var art in new[]{"Motor","Brace","Spent","Raised"})
    Check(File.Exists($"{root}/Textures/Nightwatch/{art}.png"),"fortress art "+art);
foreach(var part in ("Arm Leg Forearm Shin Wrist Claw Foot Boot Trouser Plain Shirt Short Jacket Parka Plates "+
                     "Torn Stump Bionic Peg Eye Optic Socket Blood Rips Neck").Split(' '))
    Check(File.Exists($"{root}/Textures/Nightwatch/Parts/{part}.png"),"survivor art "+part);
Check(defs.Any(d=>d.Name=="PawnRenderTreeDef" && d.Element("defName")?.Value=="NW_Survivor" &&
    d.Descendants("nodeClass").Any(x=>x.Value=="Nightwatch.SurvivorNode")),"survivor renderer");
var kinds=defs.Where(d=>d.Name=="PawnKindDef").ToArray();
Check(defs.Single(d=>(string)d.Element("defName")=="NW_Dead").Descendants("li")
    .Any(li=>(string)li.Attribute("Class")=="Nightwatch.RisenStage"),"animal traits stage");
foreach(var race in new[]{"NW_Serpent","NW_Chitin"})
    Check(defs.Single(d=>(string)d.Element("defName")==race).Descendants("capacities").Single().Value==
        (race=="NW_Serpent"?"ToxicBite":"Bite"),race+" bite type");
var mutantSprites=new HashSet<string>();
foreach(var name in Rules.Mutants.Concat(Rules.Bosses))
{
    Check(kinds.Any(k=>k.Element("defName")?.Value=="NW_"+name && k.Element("race")?.Value=="NW_Risen"),"mutant kind "+name);
    foreach(string side in new[]{"north","south","east","west"})
    {
        var file=$"{root}/Textures/Nightwatch/{name}_{side}.png";
        Check(File.Exists(file),"mutant art "+name+" "+side);
        Check(mutantSprites.Add(Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(file)))),
            "repeated mutant art "+name+" "+side);
    }
}
var beasts=kinds.Where(k=>k.Element("race")?.Value is not ("NW_Risen" or "NW_Returned")).ToArray();
var ids=kinds.Select(k=>k.Element("defName").Value).ToHashSet(StringComparer.Ordinal);
var species=beasts.Where(k=>k.Element("defName").Value.StartsWith("NW_Animal_",StringComparison.Ordinal)).ToArray();
Check(species.Length==115 && beasts.Length==species.Length+16,"species, fallback and legacy kinds");
Check(Rules.AnimalKind("ExampleMod_HuskyHybrid",ids.Contains)=="Stray" &&
    Rules.AnimalKind("Husky",ids.Contains)=="Animal_Husky","custom species fallback");
var sprites=new HashSet<string>(StringComparer.Ordinal);
foreach(var kind in species)
{
    string id=kind.Element("defName").Value.Substring("NW_Animal_".Length);
    string path="Nightwatch/Animals/"+id;
    Check(kind.Descendants("texPath").Select(t=>t.Value).SequenceEqual(new[]{path,path}),"animal texture "+id);
    foreach(var facing in new[]{"north","south","east","west"})
    {
        var file=$"{root}/Textures/{path}_{facing}.png";
        Check(sprites.Add(Convert.ToBase64String(File.ReadAllBytes(file))),"duplicate sprite "+file);
    }
}
int game=Array.IndexOf(args,"--game");
if(game>=0)
{
    foreach(string pack in new[]{"Core","Royalty","Ideology","Biotech","Anomaly","Odyssey"})
    {
        var folder=Path.Combine(args[game+1],"Data",pack,"Defs");
        if(!Directory.Exists(folder)) continue;
        var animals=Directory.EnumerateFiles(folder,"Races_Animal*.xml",SearchOption.AllDirectories)
            .SelectMany(f=>XDocument.Load(f).Root.Elements("ThingDef"))
            .Select(d=>(string)d.Element("defName")).Where(id=>!String.IsNullOrEmpty(id)).ToArray();
        if(pack=="Core") Check(animals.Length>=61,"Core animal definitions");
        foreach(var id in animals)
            Check(Rules.AnimalKind(id,ids.Contains)=="Animal_"+id,pack+" species "+id);
    }
}
Check(beasts.Any(k=>k.Element("defName")?.Value=="NW_Stray" && k.Element("race")?.Value=="NW_Feral" &&
    k.Descendants("texPath").All(t=>t.Value=="Nightwatch/Stray")),"dedicated generic beast");
foreach(var animal in beasts)
    Check(defs.Any(d=>d.Name=="ThingDef" && d.Element("defName")?.Value==animal.Element("race")?.Value),"animal race");
foreach(var patch in Directory.EnumerateFiles(root+"/Patches","*.xml")) Check(XDocument.Load(patch).Root.Name=="Patch",patch);
var siren=defs.Single(d=>d.Name=="SoundDef" && (string)d.Element("defName")=="NW_Siren");
var audio=File.ReadAllBytes(root+"/Sounds/"+siren.Descendants("clipPath").Single().Value+".wav");
Check(audio.Length>44 && audio.AsSpan(0,4).SequenceEqual("RIFF"u8) && audio.AsSpan(8,4).SequenceEqual("WAVE"u8),"siren clip");
Check(defs.Single(d=>(string)d.Element("defName")=="NW_ResetSnare").Element("workType").Value=="Construction","snare work");
foreach(var path in defs.SelectMany(d=>d.Descendants()).Where(e=>!e.HasElements && e.Name!="clipPath" && e.Value.StartsWith("Nightwatch/")).Select(e=>e.Value))
{
    string file=root+"/Textures/"+path;
    Check(File.Exists(file+".png")||new[]{"north","south","east","west"}.All(s=>File.Exists(file+"_"+s+".png")),path);
}
if(args.Contains("--release"))
{
    var dll=root+"/Assemblies/Nightwatch.dll";
    Check(Directory.GetFiles(root+"/Assemblies").Length==1 && File.Exists(dll),"assembly contents");
    using var stream=File.OpenRead(dll);
    using var reader=new PEReader(stream);
    var meta=reader.GetMetadataReader();
    var types=meta.TypeDefinitions.Select(h=>meta.GetString(meta.GetTypeDefinition(h).Name)).ToHashSet();
    foreach(var required in new[]{"FortressOverlay","Alert_FortressOpen","Alert_FortressConfirm",
        "SoundField","ShotNoise","HorseshoeGame","Approach","Readiness",
        "SoundPreview","Toss","ThrownLure","Ringing","Lures",
        "Transmitter","StartTransmission","Alert_Transmission","EvacuationResult",
        "WatchPanel","Alert_NextHorde","ZombieFactor","ResetSnare","Evacuate","QuietWait",
        "RewardWindow","NightReward","RewardPack","SurvivorLook","SurvivorNode","SurvivorWorker"})
        Check(types.Contains(required),"release includes "+required);
    Check(!meta.MethodDefinitions.Any(h=>meta.GetString(meta.GetMethodDefinition(h).Name).Contains("Probe")),"test code excluded");
    Check(!meta.FieldDefinitions.Any(h=>meta.GetString(meta.GetFieldDefinition(h).Name) is
        "useHeap" or "forceRescueRoll" or "blockGearDrop" or "rejectClinic" or "signalStage"),"test switches excluded");
    Check(meta.AssemblyReferences.All(h=>!meta.GetString(meta.GetAssemblyReference(h).Name).Contains("Harmony")),"standalone");
    Check(File.Exists("Nightwatch/About/Preview.png"),"mod preview");
    Check(XDocument.Load("Nightwatch/About/About.xml").Root.Element("supportedVersions").Value=="1.7","target");
}
Console.WriteLine($"{assertions} checks passed.");
