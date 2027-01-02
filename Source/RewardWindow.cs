using UnityEngine;
namespace Nightwatch;

internal sealed class RewardWindow : Window
{
    readonly WatchMap watch;
    readonly NightReward reward;
    static readonly Color[] Colors={
        new(.77f,.76f,.73f),new(.58f,.86f,.60f),new(.42f,.77f,1f),new(.84f,.65f,1f),new(1f,.78f,.32f)
    };
    public override Vector2 InitialSize => new(Math.Min(UI.screenWidth-16,46+reward.offers.Count*226),418);

    internal RewardWindow(WatchMap watch,NightReward reward)
    {
        this.watch=watch;
        this.reward=reward;
        forcePause=absorbInputAroundWindow=draggable=true;
        closeOnAccept=false;
    }

    public override void PostOpen()
    {
        base.PostOpen();
        reward.announce=false;
    }

    public override void DoWindowContents(Rect r)
    {
        if(!watch.rewards.Contains(reward) || !Find.Maps.Contains(watch.map))
        {
            Close();
            return;
        }
        bool retry=reward.Locked;
        Text.Font=GameFont.Medium;
        string heading=Rules.Horde(reward.night) ? "Horde survived" : "Night survived";
        Widgets.Label(new Rect(0,0,r.width,36),$"{heading}  /  Night {reward.night}");
        Text.Font=GameFont.Small;
        string action=retry ? "Delivery pending. Retry or change the drop spot in Watch." : "Choose one reward for this settlement.";
        Widgets.Label(new Rect(0,40,r.width,42),watch.map.Parent.LabelCap+"   ·   "+action);
        float w=(r.width+10)/reward.offers.Count-10;
        var oldAnchor=Text.Anchor;
        var oldColor=GUI.color;
        int picked=-1;
        for(int i=0;i<reward.offers.Count;i++)
        {
            var pack=RewardPack.Get(reward.offers[i]);
            float x=i*(w+10);
            var card=new Rect(x,82,w,244);
            bool available=pack?.Available==true;
            bool enabled=available && (!retry || reward.selected==i);
            var color=Colors[pack?.tier??0];
            Widgets.DrawBoxSolid(card,new Color(.08f,.10f,.12f));
            Widgets.DrawBoxSolid(new Rect(x,82,w,4),color);
            if(enabled && Mouse.IsOver(card)) Widgets.DrawLightHighlight(card);
            Text.Anchor=TextAnchor.MiddleCenter;
            GUI.color=color;
            Widgets.Label(new Rect(x,91,w,26),pack==null?"UNAVAILABLE":RewardPack.Tiers[pack.tier].ToUpperInvariant());
            GUI.color=oldColor;
            if(pack?.pawn=="Colonist")
                GUI.DrawTexture(new Rect(x+(w-46)/2,129,46,46),Faction.OfPlayer.def.FactionIcon);
            else if(available)
            {
                // Large animal graphics can extend well beyond their icon rect.
                int size=pack.pawn=="Thrumbo" ? 40 : 58;
                Widgets.DefIcon(new Rect(x+(w-size)/2,155-size/2,size,size),pack.Icon);
            }
            Widgets.Label(new Rect(x+3,183,w-6,34),pack?.title??"Missing reward");
            if(w<195) Text.Font=GameFont.Tiny;
            GUI.color=new Color(.76f,.82f,.86f);
            Widgets.Label(new Rect(x+4,213,w-8,63),available ? string.Join("\n",pack.Contents()) : "Content unavailable");
            GUI.color=oldColor;
            Text.Font=GameFont.Small;
            if(enabled)
            {
                if(Widgets.ButtonText(new Rect(x+10,280,w-20,34),retry ? "Retry delivery" : "Choose")) picked=i;
            }
            else if(available) Widgets.DrawBoxSolid(card,new Color(0,0,0,.6f));
        }
        GUI.color=oldColor;
        Text.Anchor=oldAnchor;
        if(picked>=0)
        {
            watch.Claim(reward,picked);
            Close();
            return;
        }
        Widgets.Label(new Rect(0,344,r.width-170,34),"Saved in Watch until delivered.");
        if(Widgets.ButtonText(new Rect(r.width-155,338,155,38),retry ? "Close" : "Choose Later")) Close();
    }
}
