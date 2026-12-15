namespace RealLifeOverhaul.Flare
{
    /// <summary>What the player is writing in Flare's compose sheet: the built part, the typed text, the picture.</summary>
    public sealed class FlareCompose
    {
        public FlareSource Kind = FlareSource.Life;   // Life: a moment of now; a draft's source; Report, Review, Announce or Reply
        public int Draft = -1;           // a moment from a draft
        public int Arg;                  // a report's kind, a review's stars, an announcement's kind
        public string Place, Name;       // the business it is about
        public string District;          // a report's, a moment's
        public FlareTone Tone = FlareTone.Cheerful;
        public bool ToneChosen;          // the player picked the tone (else the one that suits it best)
        public bool Tag = true;          // a draft's friend tagged
        public string Mention;           // an account called on: "o:0", "b:name", "p:player"
        public string Text;              // typed
        public string Pic;               // "f:" a picture of the player's
        public int ReplyTo = -1;         // a reply's post
        public int When = -1;            // an event's hour (day * 24 + hour)
        public string Tags;              // tags picked from the chips, a space between each
        public int PromoteReach;         // residents a day a promotion buys, 0 when the post is free
        public int PromoteDays = 1;
        public int PromoteMask;          // districts, a bit each; 0 is the business's own
        public int ScheduleHour = -1;    // the hour it should land, -1 now
        public bool Poll;
        public int Give;                 // a giveaway's size (1 to 5) on a moment of now, 0 for none (FlareGiveRules)
        public int Quality = -1;         // a reply sheet's answer: its quality by FlareReplyRules, -1 to judge it by its words

        public void Reset()
        {
            Kind = FlareSource.Life;
            Draft = -1;
            Arg = 0;
            Place = Name = District = Mention = Text = Pic = Tags = null;
            Tone = FlareTone.Cheerful;
            ToneChosen = false;
            Tag = true;
            ReplyTo = -1;
            When = -1;
            PromoteReach = 0;
            PromoteDays = 1;
            PromoteMask = 0;
            ScheduleHour = -1;
            Poll = false;
            Give = 0;
            Quality = -1;
        }
    }
}
