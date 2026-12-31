using System;
using System.Globalization;
using UnityEngine;

namespace FLow
{
    // The backend exposes an authenticated cached response, never a blocking network call.
    public interface IMonthlySeasonBackend : IMonthlyPassBackend
    {
        bool TryGetSeason(out MonthlySeasonSample sample);
    }

    public struct MonthlySeasonSample
    {
        public string ownerUid,seasonId;
        public long serverTime,startAt,endAt; // UTC Unix milliseconds
    }

    internal sealed class MonthlySeasonTime
    {
        internal static string IdAt(long ms) =>
            DateTimeOffset.FromUnixTimeMilliseconds(ms).ToString("yyyy-MM",CultureInfo.InvariantCulture);

        internal static bool TryGetCalendarBounds(string id,out long first,out long end)
        {
            first=end=0;
            if(id==null || id.Length!=7 || id=="9999-12" ||
                !DateTimeOffset.TryParseExact(id+"-01","yyyy-MM-dd",CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal|DateTimeStyles.AdjustToUniversal,out var date))return false;
            first=date.ToUnixTimeMilliseconds();
            end=date.AddMonths(1).ToUnixTimeMilliseconds();
            return true;
        }

        internal static string PreviousIdAt(long ms)
        {
            var date=DateTimeOffset.FromUnixTimeMilliseconds(ms);
            return date.Year==1 && date.Month==1 ? "" : date.AddMonths(-1).ToString("yyyy-MM",CultureInfo.InvariantCulture);
        }
        internal static string PreviousId(string id) =>
            TryGetCalendarBounds(id,out var first,out _) ? PreviousIdAt(first) : "";

        internal static long BreakMilliseconds(double hours) =>
            hours>=0 && hours<=24 ? (long)(hours*3600000) : 14400000L;

        internal static long GetNextSeasonStartAt(long end,double hours) =>
            end<=0 ? 0 : end+(long)(Math.Max(0,Math.Min(24,hours))*3600000);

        internal static bool HasValidBounds(string id,long opening,long end) =>
            TryGetCalendarBounds(id,out var first,out var next) && first<=opening && opening<end && end==next;

        internal static bool IsServerSeason(MonthlySeasonSample s) =>
            s.serverTime>0 && HasValidBounds(s.seasonId,s.startAt,s.endAt) &&
            TryGetCalendarBounds(s.seasonId,out var first,out _) && first<=s.serverTime && s.serverTime<s.endAt;

        internal static bool IsLaterMonth(string candidate,string current) =>
            TryGetCalendarBounds(candidate,out long first,out _) &&
            (!TryGetCalendarBounds(current,out _,out long end) || first>=end);

        internal static long ClampOpening(string id,long start,double hours) =>
            TryGetCalendarBounds(id,out var first,out _) ? Math.Max(start,first+BreakMilliseconds(hours)) : start;

        internal static bool RepairBounds(string id,ref long opening,ref long end,double hours)
        {
            if(HasValidBounds(id,opening,end) || !TryGetCalendarBounds(id,out var first,out var next))return false;
            opening=first+BreakMilliseconds(hours);
            end=next;
            return true;
        }

        internal static long AlignServerClock(long incoming,long previous,double elapsed) =>
            Math.Max(incoming,previous+(long)(Math.Max(0,elapsed)*1000));

        string owner;
        long anchor,lastSample;
        double received;
        internal string ServerSeason {get;private set;}
        internal long Opening {get;private set;}

        internal void ObserveIdentity(string uid)
        {
            if(owner==uid)return;
            owner=uid;
            ServerSeason=null;
            anchor=lastSample=Opening=0;
        }

        internal bool TryApplyServerSeason(MonthlySeasonSample s,double realtime)
        {
            if(string.IsNullOrWhiteSpace(owner) || owner!=s.ownerUid || !IsServerSeason(s) ||
                s.serverTime<anchor || s.serverTime==lastSample)return false;
            anchor=lastSample==0?s.serverTime:AlignServerClock(s.serverTime,anchor,realtime-received);
            lastSample=s.serverTime;
            received=realtime;
            ServerSeason=s.seasonId;
            Opening=ClampOpening(s.seasonId,s.startAt,FlowGame.SeasonBreakHours);
            return true;
        }

        internal long CurrentTime(long fallback,double realtime) =>
            lastSample==0?fallback:AlignServerClock(anchor,anchor,realtime-received);
    }

    public sealed partial class FlowGame
    {
        readonly MonthlySeasonTime seasonTime=new MonthlySeasonTime();
        internal long MonthlyNowMs {get;private set;}
        internal long MonthlyOpening {get;private set;}
        internal long MonthlyEnd {get;private set;}
        internal bool MonthlyBreak => MonthlyNowMs<MonthlyOpening;
        internal string PreviousMonthlySeason => MonthlySeasonTime.PreviousId(MonthlySeason);

        long ReadMonthlyTime()
        {
            string uid=PassOwner;
            seasonTime.ObserveIdentity(uid);
            double now=Time.realtimeSinceStartupAsDouble;
            if(!string.IsNullOrEmpty(uid) && LeaderboardBackend is IMonthlySeasonBackend service)
            {
                try
                {
                    if(service.IsOnline && service.TryGetSeason(out var sample) && service.OwnerUid==uid)
                        seasonTime.TryApplyServerSeason(sample,now);
                }
                catch(Exception e) { Debug.LogWarning("Monthly time unavailable: "+e.GetType().Name); }
            }
            var utc=DateTimeOffset.UtcNow;
            long fallback=RemoteConfig==null?utc.ToUnixTimeMilliseconds():EventNow*1000L+utc.Millisecond;
            return seasonTime.CurrentTime(fallback,now);
        }

        void UpdateMonthlyBounds()
        {
            long opening=monthlyPasses?.Opening??0,end=monthlyPasses?.End??0;
            MonthlySeasonTime.RepairBounds(MonthlySeason,ref opening,ref end,SeasonBreakHours);
            if(MonthlySeason==seasonTime.ServerSeason)opening=seasonTime.Opening;
            opening=MonthlySeasonTime.ClampOpening(MonthlySeason,opening,SeasonBreakHours);
            MonthlyOpening=opening;
            MonthlyEnd=end;
            monthlyPasses?.StoreBounds(opening,end);
            ui?.TickRankSeason();
        }
    }
}
