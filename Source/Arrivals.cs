namespace Nightwatch;

internal sealed class Approach : IExposable
{
    internal IntVec3 entry=IntVec3.Invalid;
    internal int remaining, blocked;
    public void ExposeData()
    {
        Scribe_Values.Look(ref entry,"entry",IntVec3.Invalid);
        Scribe_Values.Look(ref remaining,"remaining");
        Scribe_Values.Look(ref blocked,"blocked");
    }
}

public partial class WatchMap
{
    List<Approach> approaches=new();
    int firstRoute;
    internal IntVec3 settlement=IntVec3.Invalid;
    int outskirts;

    // A distant turret or solitary outbuilding should not pull the horde away from home.
    void LocateSettlement()
    {
        settlement=IntVec3.Invalid;
        if(!Rules.Horde(night)) return;
        var sites=map.listerBuildings.allBuildingsColonist.Select(b=>b.Position).ToArray();
        if(sites.Length==0) sites=map.areaManager.Home.ActiveCells.ToArray();
        if(sites.Length==0) return;
        int mid=sites.Length/2;
        settlement=new IntVec3(sites.Select(c=>c.x).Order().ElementAt(mid),0,
            sites.Select(c=>c.z).Order().ElementAt(mid));
        int radiusSquared=sites.Select(c=>c.DistanceToSquared(settlement)).Order().ElementAt((sites.Length-1)*4/5);
        outskirts=Math.Clamp((int)Math.Sqrt(radiusSquared)+8,16,60);
    }
    internal bool AtOutskirts(IntVec3 cell) => !settlement.IsValid || cell.InHorDistOf(settlement,outskirts);

    void SaveApproaches()
    {
        Scribe_Collections.Look(ref approaches,"nwApproaches",LookMode.Deep);
        Scribe_Values.Look(ref settlement,"nwSettlement",IntVec3.Invalid);
        Scribe_Values.Look(ref outskirts,"nwOutskirts");
        Scribe_Values.Look(ref firstRoute,"nwFirstRoute");
        approaches??=new();
    }

    string Direction(IntVec3 c)=>Rules.Approach(c.x,c.z,map.Size.x,map.Size.z);
    string Incoming => pending==0 ? "No new arrivals." : approaches.Count==0 ?
        $"{pending} delayed. No clear edge. The dead will keep trying until dawn." :
        $"{pending} incoming. "+string.Join(", ",approaches.Select(a=>$"{a.remaining} from the {Direction(a.entry)}"))+".";

    bool FindApproach(out IntVec3 cell,Approach replacing=null)
    {
        bool Separate(IntVec3 c)
        {
            foreach(var a in approaches)
                if(a!=replacing && a.remaining>0 && (a.entry.InHorDistOf(c,24) ||
                    Direction(c)==Direction(a.entry))) return false;
            return CanEnter(c);
        }
        if(CellFinder.TryFindRandomEdgeCellWith(c=>Rules.NearCorner(c.x,c.z,map.Size.x,map.Size.z)
            && Separate(c),map,0f,out cell)) return true;
        return CellFinder.TryFindRandomEdgeCellWith(Separate,map,0f,out cell);
    }

    void PlanApproaches()
    {
        approaches.Clear();
        firstRoute=blockedTicks=0;
        waveEntry=IntVec3.Invalid;
        int group=queuedBoss=="Broodmother"?Math.Min(5,pending):1;
        int wanted=Rules.Horde(night)?Math.Min(3,pending-group+1):1;
        for(int i=0;i<wanted && pending>0;i++)
        {
            if(!FindApproach(out var cell)) break;
            approaches.Add(new Approach { entry=cell,remaining=1 });
        }
        if(approaches.Count==0) return;
        waveEntry=approaches[0].entry;
        int left=pending;
        for(int i=0;i<approaches.Count;i++)
        {
            int n=(left+approaches.Count-i-1)/(approaches.Count-i);
            if(i==0) n=Math.Max(n,group);
            approaches[i].remaining=n;
            left-=n;
        }
    }

    void AdmitWave()
    {
        // Only a pending first boss can use the exception. Never refill an admitted slot.
        if(queuedBoss!=null && (NW.Game.settings.mutantPercent==0 || HasBoss)) queuedBoss=null;
        int allowed=Rules.ArrivalRoom(NW.Game.settings.limit,Count,night==7 && queuedBoss!=null);
        if(pending>allowed)
        {
            int cut=pending-allowed;
            for(int i=approaches.Count-1;i>=0 && cut>0;i--)
            {
                int n=Math.Min(approaches[i].remaining,cut);
                cut-=n;
                approaches[i].remaining-=n;
            }
            pending=allowed;
        }
        if(pending<=0) return;
        if(approaches.Count==0)
        {
            // Preserve a legacy wave already in progress.
            if(waveEntry.IsValid)
                approaches.Add(new Approach{entry=waveEntry,remaining=pending,blocked=blockedTicks});
            else
            {
                blockedTicks+=30;
                if(blockedTicks<Rules.RerouteTicks) return;
                PlanApproaches();
                if(approaches.Count==0) return;
                Messages.Message(Incoming,new LookTargets(approaches.Select(a=>new TargetInfo(a.entry,map))),
                    MessageTypeDefOf.ThreatBig,false);
            }
        }
        // The same eight slots are shared by all approaches. Keep the boss
        // and her hounds together, even if only one edge cell is free.
        int budget=Math.Min(8,pending);
        int active=approaches.Count(a=>a.remaining>0);
        int start=queuedBoss!=null || packRemaining>0 ? 0 : firstRoute%approaches.Count;
        for(int i=0;i<approaches.Count && budget>0;i++)
        {
            int index=(start+i)%approaches.Count;
            var a=approaches[index];
            if(a.remaining==0) continue;
            int slots=(budget+active-1)/active;
            active--;
            if(index==0 && (queuedBoss=="Broodmother" || packRemaining>0))
                slots=Math.Max(slots,Math.Min(budget,packRemaining>0?packRemaining:5));
            int before=a.remaining;
            foreach(var cell in GenRadial.RadialCellsAround(a.entry,8,true))
            {
                if(!CellRect.WholeMap(map).IsOnEdge(cell) || !CanEnter(cell)) continue;
                SpawnArrival(cell,index==0);
                a.remaining--; pending--; budget--;
                if(trackingHorde) arrivals++;
                if(--slots==0 || a.remaining==0) break;
            }
            if(before==a.remaining) CheckBlocked(a);
            else a.blocked=0;
        }
        firstRoute=(start+1)%approaches.Count;
        waveEntry=approaches[0].entry;
    }

    void CheckBlocked(Approach a)
    {
        a.blocked+=30;
        if(a.blocked<Rules.RerouteTicks) return;
        a.blocked=0;
        if(!FindApproach(out var cell,a) && !CellFinder.TryFindRandomEdgeCellWith(CanEnter,map,0f,out cell)) return;
        a.entry=cell;
        Messages.Message($"Entry blocked. {a.remaining} incoming redirected to the {Direction(cell)}.",
            new TargetInfo(cell,map),MessageTypeDefOf.ThreatBig,false);
    }
}
