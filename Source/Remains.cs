using System.Xml;
namespace Nightwatch;

// Append a zero-coverage source of vital functions only to reanimated bodies.
// Preserve part order, including left/right limbs. Living pawns and incoming
// raid zombies still need their brains and organs to survive.
public class ReturnedBody : PatchOperation
{
    protected override bool ApplyWorker(XmlDocument xml)
    {
        var bodies=xml.SelectNodes("Defs/BodyDef[defName]").Cast<XmlElement>()
            .GroupBy(d=>d["defName"].InnerText).ToDictionary(g=>g.Key,g=>g.First());
        var made=new HashSet<string>();
        string CopyBody(string id)
        {
            string name=id=="Human" ? "NW_ReturnedBody" : "NW_Returned_"+id;
            if(!made.Add(name)) return name;
            var body=(XmlElement)bodies[id].CloneNode(true);
            body.RemoveAttribute("Name");
            body["defName"].InnerText=name;
            if(id=="Human") body["label"].InnerText="reanimated human";
            var extra=xml.CreateElement("li");
            extra.InnerXml="<def>NW_Reanimation</def><coverage>0</coverage><depth>Inside</depth>";
            body["corePart"]["parts"].AppendChild(extra);
            xml.DocumentElement.AppendChild(body);
            return name;
        }
        CopyBody("Human");

        // Read the installed species' actual anatomy before XML inheritance.
        // Keep Nightwatch's stats and graphics, sharing one race per combination
        // of combat profile and body. Inactive expansions need no references.
        var things=xml.SelectNodes("Defs/ThingDef").Cast<XmlElement>().ToArray();
        var parents=things.Where(t=>t.HasAttribute("Name")).GroupBy(t=>t.GetAttribute("Name"))
            .ToDictionary(g=>g.Key,g=>g.First());
        var races=things.Where(t=>t["defName"]!=null).GroupBy(t=>t["defName"].InnerText)
            .ToDictionary(g=>g.Key,g=>g.First());
        string BodyOf(XmlElement race)
        {
            while(race!=null)
            {
                if(race["race"]?["body"] is XmlElement body) return body.InnerText;
                if(!parents.TryGetValue(race.GetAttribute("ParentName"),out race)) break;
            }
            return null;
        }
        const string prefix="NW_Animal_";
        var kinds=xml.SelectNodes("Defs/PawnKindDef[starts-with(defName,'NW_Animal_')]").Cast<XmlElement>().ToArray();
        var profiles=kinds.Select(k=>k["race"].InnerText).Append("NW_Feral").Distinct()
            .ToDictionary(id=>id,id=>BodyOf(races[id]));
        foreach(var profile in profiles)
        {
            var race=races[profile.Key];
            if(!race.HasAttribute("Name")) race.SetAttribute("Name",profile.Key+"Base");
            var body=race["race"]["body"] ?? race["race"].AppendChild(xml.CreateElement("body"));
            body.InnerText=CopyBody(profile.Value);
        }
        foreach(var kind in kinds)
        {
            string profile=kind["race"].InnerText;
            if(!races.TryGetValue(kind["defName"].InnerText.Substring(prefix.Length),out var source)) continue;
            string id=BodyOf(source);
            if(id==null || id==profiles[profile] || !bodies.TryGetValue(id,out var anatomy) ||
                anatomy["corePart"]?["parts"]==null) continue;
            string variant=profile+"_"+id;
            kind["race"].InnerText=variant;
            if(!made.Add(variant)) continue;
            var race=xml.CreateElement("ThingDef");
            race.SetAttribute("ParentName",races[profile].GetAttribute("Name"));
            race.InnerXml=$"<defName>{variant}</defName><race><body>{CopyBody(id)}</body></race>";
            // Crabs bite with teeth, while snails use the mouth group.
            if(id is "Crab" or "Snail")
            {
                var tools=(XmlElement)races["NW_Chitin"]["tools"].CloneNode(true);
                tools["li"]["linkedBodyPartsGroup"].InnerText=id=="Crab" ? "Teeth" : "Mouth";
                race.AppendChild(tools);
            }
            xml.DocumentElement.AppendChild(race);
        }
        return true;
    }
}

static class Remains
{
    // Keep structural and stable chronic conditions. Disease progression,
    // drug timers and skill decay depend on the living pawn's other trackers.
    static bool Transferable(Hediff h) =>
        (h.Part != null && h is Hediff_Implant or Hediff_Injury) ||
        (h.def.chronic && h.def.comps.NullOrEmpty() && !h.def.tendable);

    public static bool Headless(Pawn former) => !former.health.hediffSet.HasHead ||
        former.health.hediffSet.GetMissingPartsCommonAncestors().Any(h=>h.Part.def.defName=="Skull");

    public static void Inherit(Pawn former, Pawn risen)
    {
        // Losing the last working leg can down an animal. Suppress RimWorld's
        // random death-on-downing roll only while replaying the old injuries.
        float previous=risen.health.overrideDeathOnDownedChance;
        if (former.RaceProps.Animal) risen.health.overrideDeathOnDownedChance=0;
        try { CopyHealth(former,risen); }
        finally { risen.health.overrideDeathOnDownedChance=previous; }
    }

    static void CopyHealth(Pawn former, Pawn risen)
    {
        var original = former.health.hediffSet;
        var body = risen.RaceProps.body;
        var health = risen.health;
        // Match by anatomy and sibling order in case another mod added parts.
        BodyPartRecord Match(BodyPartRecord part)
        {
            if (part.parent == null) return body.corePart;
            var parent = Match(part.parent);
            int index = part.parent.parts.TakeWhile(p=>p!=part).Count(p=>p.def==part.def);
            return parent?.parts.Where(p=>p.def==part.def).ElementAtOrDefault(index);
        }
        foreach (var loss in original.GetMissingPartsCommonAncestors())
        {
            var part = Match(loss.Part);
            if (part?.def.defName=="Skull") part = part.parent;
            if (part == null || part.IsCorePart || health.hediffSet.PartIsMissing(part)) continue;
            var missing = (Hediff_MissingPart)HediffMaker.MakeHediff(HediffDefOf.MissingBodyPart,risen,part);
            missing.lastInjury = loss.lastInjury;
            missing.IsFresh = false;
            if (health.WouldDieAfterAddingHediff(missing)) continue;
            health.AddHediff(missing);
        }
        // Replacement limbs create their own missing subparts. Install them
        // before applying wounds, and never share hediff instances with a corpse.
        foreach (var old in original.hediffs.Where(Transferable)
                     .OrderBy(h=>h is Hediff_AddedPart ? 0 : h is Hediff_Implant ? 1 : 2))
        {
            var part = old.Part == null ? null : Match(old.Part);
            if (old.Part != null && (part == null || health.hediffSet.PartIsMissing(part))) continue;
            var copy = HediffMaker.MakeHediff(old.def,risen,part);
            copy.CopyFrom(old);
            if (copy is Hediff_Injury wound && old is Hediff_Injury injury)
            {
                wound.destroysBodyParts = injury.destroysBodyParts;
                // Preserve damage without immediately killing the new pawn a second time.
                wound.Severity = Math.Min(wound.Severity, health.hediffSet.GetPartHealth(part)-1);
                if (wound.Severity <= 0) continue;
                if (old.TryGetComp<HediffComp_TendDuration>() is { } tend &&
                    copy.TryGetComp<HediffComp_TendDuration>() is { } treatment)
                {
                    treatment.tendTicksLeft = tend.tendTicksLeft;
                    treatment.tendQuality = tend.tendQuality;
                }
            }
            if (health.WouldDieAfterAddingHediff(copy)) continue;
            health.AddHediff(copy);
            copy.ageTicks = old.ageTicks;
        }
    }
}
