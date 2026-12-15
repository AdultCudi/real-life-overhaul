using System;
using System.Collections.Generic;
using RealLifeOverhaul.Family;
using RealLifeOverhaul.Roommates;

namespace RealLifeOverhaul
{
    public static partial class Wiring
    {
        /// <summary>
        /// The people drawn in the game's detailed model (CharacterBridges) with the three casts that put them out: the family's
        /// (the partner, and Mom at the wedding), the social life's (anybody the player has met) and the roommate's. Strangers,
        /// officials, guests and staff are never named. Asked on the frames of a black or loading screen only, where nothing here
        /// allocates: the entries are used again at every ask.
        /// </summary>
        public static class KnownPeopleLinks
        {
            private static readonly KnownPerson[] Entries = new KnownPerson[PersonDoubleRules.MostListed];
            private static int _used;
            private static SocialPerson _savedMate;   // the roommate as the save has them, while the loading screen is up

            internal static void Connect()
            {
                CharacterBridges.Reset();
                CharacterBridges.Known = Known;
                CharacterBridges.Ready = Ready;
            }

            internal static void Disconnect()
            {
                CharacterBridges.Reset();
                _used = 0;
                _savedMate = null;
                Array.Clear(Entries, 0, Entries.Length);   // and the bodies they name
            }

            // ---------------------------------------------------------------- who

            private static void Known(List<KnownPerson> into)
            {
                try
                {
                    _used = 0;
                    _savedMate = null;
                    if (UI.Load.LoadScene.isLoading)
                    {
                        Saved(into);
                        return;
                    }
                    SocialCast social = People();
                    SocialPerson mate = Mate();
                    Out(into, social, mate);
                    Waiting(into, social, mate);
                }
                catch (Exception e)
                {
                    into.Clear();
                    Fault("KnownPeopleLinks.Known", e);
                }
            }

            // Everybody known who is out now, one sitting in the player's car among them: they stand there again in a moment.
            private static void Out(List<KnownPerson> into, SocialCast social, SocialPerson mate)
            {
                FamilyCast family = FamilyDirector.Instance != null ? FamilyDirector.Instance.Cast : null;
                CityPerson partner = family?.KnownOut(0), mother = family?.KnownOut(2);
                if (partner != null)
                {
                    Add(into, KnownCast.Partner, -1, Partner.Seed, Partner.Female, 0, partner);
                }
                if (mother != null)
                {
                    Add(into, KnownCast.Mother, -1, FixedPeople.MomSeed, FixedPeople.MomFemale, FixedPeople.MomAge, mother);
                }
                for (int i = 0; social != null && i < SocialCast.Size; i++)
                {
                    SocialPerson who = SocialState.Get(social.OutPerson(i));
                    CityPerson body = who != null && who.Met ? social.BodyOf(i) : null;
                    if (body != null)
                    {
                        Add(into, KnownCast.Social, who.Index, who.Seed, who.Female, who.Age, body);
                    }
                }
                CityPerson home = mate != null ? RoommateDirector.Instance.Cast?.Body : null;
                if (home != null)
                {
                    Add(into, KnownCast.Roommate, -1, mate.Seed, mate.Female, mate.Age, home);
                }
            }

            // Who the player is likely to meet next: the one the plan is with, then those who wait at home.
            private static void Waiting(List<KnownPerson> into, SocialCast social, SocialPerson mate)
            {
                SocialPerson plan = social != null && social.HasRoom && SocialState.Plan.Active ? SocialState.Get(SocialState.Plan.Person) : null;
                if (plan != null && plan.Met && !Listed(KnownCast.Social, plan.Index))
                {
                    Add(into, KnownCast.Social, plan.Index, plan.Seed, plan.Female, plan.Age, null);
                }
                if (FamilyApi.HasPartner && !Listed(KnownCast.Partner, -1))
                {
                    Add(into, KnownCast.Partner, -1, Partner.Seed, Partner.Female, 0, null);   // the age is worked out when they are dressed
                }
                if (mate != null && !Listed(KnownCast.Roommate, -1))
                {
                    Add(into, KnownCast.Roommate, -1, mate.Seed, mate.Female, mate.Age, null);
                }
            }

            // Behind the loading screen no feature has read its people yet, so from the save's own lines: the partner, as the social
            // life has them, and the roommate. Whoever the plan is with waits for the first door, that record being the social life's own.
            private static void Saved(List<KnownPerson> into)
            {
                Dictionary<string, string> data = SaveGameManager.Current?.modData;
                if (data == null)
                {
                    return;
                }
                var met = new List<SocialPerson>(SocialRules.BaseCast);
                if (Settings.Social)
                {
                    SocialState.PeekMet(data, met);   // (the looks kept from the street are noted on the way)
                }
                SocialPerson partner = Settings.Family ? PartnerOf(met) : null;
                if (partner != null)
                {
                    int age = partner.Age >= 18 ? Math.Min(partner.Age, 85) : FamilyCast.PartnerAge(partner.Seed);   // as Partner.LookAge says it once it can be asked
                    Add(into, KnownCast.Partner, -1, partner.Seed, partner.Female, age, null);
                }
                RoommateState flat = RoommateSettings.Enabled && data.TryGetValue(RoommateStore.Key, out string line) ? RoommateStore.Read(line, out _) : null;
                if (flat != null && flat.Living)
                {
                    RoommateRules.Mend(flat.Mate, ByIndex(met, flat.Mate.Friend));   // as the feature puts its own copy right before they are shown
                    _savedMate = flat.Mate.Person;
                    Add(into, KnownCast.Roommate, -1, _savedMate.Seed, _savedMate.Female, _savedMate.Age, null);
                }
            }

            private static SocialPerson PartnerOf(List<SocialPerson> met)
            {
                SocialPerson dating = null;
                for (int i = 0; i < met.Count; i++)
                {
                    if (met[i].Stage == SocialStage.Partner)
                    {
                        return met[i];
                    }
                    dating = dating ?? (met[i].Together ? met[i] : null);
                }
                return dating;
            }

            private static SocialPerson ByIndex(List<SocialPerson> met, int index)
            {
                for (int i = 0; i < met.Count; i++)
                {
                    if (met[i].Index == index)
                    {
                        return met[i];
                    }
                }
                return null;
            }

            // ---------------------------------------------------------------- their light body

            private static bool Ready(KnownPerson person)
            {
                bool built = false;
                try
                {
                    person.Body = null;
                    switch (person.Cast)
                    {
                        case KnownCast.Partner:
                            person.Body = FamilyDirector.Instance != null ? FamilyDirector.Instance.Cast?.ReadyPartner(person.Seed, person.Female, person.Age, out built) : null;
                            break;
                        case KnownCast.Social:
                            SocialPerson friend = SocialState.Get(person.Index);
                            SocialCast social = People();
                            person.Body = social?.Ready(friend, OtherWaiting(person, social), out built);
                            Fill(person, friend);
                            break;
                        case KnownCast.Roommate:
                            SocialPerson mate = _savedMate ?? Mate();
                            person.Body = mate != null && RoommateDirector.Instance != null ? RoommateDirector.Instance.Cast?.Ready(mate, out built) : null;
                            Fill(person, mate);
                            break;
                        default:
                            break;   // Mom at the wedding is never made ahead: she comes out behind the wedding's own black screen
                    }
                    return built;
                }
                catch (Exception e)
                {
                    person.Body = null;
                    CharacterBridges.ReadyFailed = true;
                    Fault("KnownPeopleLinks.Ready", e);
                    return true;
                }
            }

            // Dressing Mom or Alex puts their record right first (FixedPeople): the entry says what the body now wears.
            private static void Fill(KnownPerson person, SocialPerson who)
            {
                if (who != null)
                {
                    person.Seed = who.Seed;
                    person.Female = who.Female;
                    person.Age = who.Age;
                }
            }

            // Another of the social life's on the list who is not out: the body that wears them is left alone. -1 for nobody.
            private static int OtherWaiting(KnownPerson person, SocialCast social)
            {
                for (int i = 0; social != null && i < _used; i++)
                {
                    KnownPerson other = Entries[i];
                    if (other != person && other.Cast == KnownCast.Social && other.Index != social.OutPerson(0) && other.Index != social.OutPerson(1))
                    {
                        return other.Index;
                    }
                }
                return -1;
            }

            // ---------------------------------------------------------------- the list

            private static SocialCast People()
            {
                return Settings.Social && SocialState.Loaded && SocialDirector.Instance != null ? SocialDirector.Instance.Cast : null;
            }

            // The roommate, their copy put right first as it is before they are shown at home; null without one.
            private static SocialPerson Mate()
            {
                RoommateDirector director = RoommateDirector.Instance;
                if (director == null || !director.Running || !director.State.Living)
                {
                    return null;
                }
                director.Mend();
                return director.State.Mate.Person;
            }

            private static bool Listed(KnownCast cast, int index)
            {
                for (int i = 0; i < _used; i++)
                {
                    if (Entries[i].Cast == cast && Entries[i].Index == index)
                    {
                        return true;
                    }
                }
                return false;
            }

            private static void Add(List<KnownPerson> into, KnownCast cast, int index, int seed, bool female, int age, CityPerson body)
            {
                if (_used >= Entries.Length)
                {
                    return;
                }
                KnownPerson person = Entries[_used] ?? (Entries[_used] = new KnownPerson());
                _used++;
                person.Cast = cast;
                person.Index = index;
                person.Seed = seed;
                person.Female = female;
                person.Age = age;
                person.Body = body;
                into.Add(person);
            }
        }
    }
}
