// Hallow Home 1.4 - the camera event timeline.
//   Which sensors belong to a camera: its motion / person / doorbell sensors, found by name (binary_sensor.front_door_motion goes
//   with camera.front_door) or picked by you on the camera page; the camera's own entity adds its offline times.
//   Where the events come from: Home Assistant's history API, one request per camera and range -
//     GET /api/history/period/<start>?filter_entity_id=a,b,c&end_time=<end>&minimal_response&no_attributes
//   (one list per entity, oldest first; the first entry is the state at <start>). A binary sensor's on -> off is one event with
//   its length; an event entity (a doorbell press) is one moment; the camera's unavailable -> back is "offline".
//   Pictures: Home Assistant doesn't keep a picture per event, and its camera proxy only gives the picture now - so a past event
//   has no picture, and Hallow Home never makes one up. The one exception: an image entity that goes with the camera (some
//   integrations keep "the last event's picture" as image.<camera>_...) - its picture is shown on the event it was taken for
//   (the image's time within 90 s of the event), never on any other.
//   Rate: fetched when the camera page opens (or the range changes), kept, refreshed while the page is open - every minute for
//   today / 24 h, every 5 minutes for 7 days, never more than once per 15 s for one camera and range.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace HallowHome
{
    // one sensor on a camera's timeline: what kind of events it gives (motion / person / ring / offline / image)
    public class CamSensor
    {
        public Entity Entity; public string Kind; public bool Manual;
        public string Id { get { return Entity.Id; } }
    }

    // one thing that happened: when, what, for how long (End null = a moment, like a doorbell press; Ongoing = still on now)
    public class CamEvent
    {
        public DateTime Start; public DateTime? End; public bool Ongoing, StartedBefore; public string Kind, Sensor, SensorId;
        public string Thumb;   // an image entity whose picture belongs to this event, or null
        public TimeSpan? Length { get { return End == null ? (TimeSpan?)null : End.Value - Start; } }
        public string What
        {
            get
            {
                switch (Kind)
                {
                    case "person": return "Person seen";
                    case "ring": return "Doorbell rang";
                    case "offline": return "Camera offline";
                    default: return "Motion";
                }
            }
        }
        public string Icon { get { return Kind == "person" ? "user-group" : Kind == "ring" ? "bell" : Kind == "offline" ? "plug" : "eye"; } }   // icons Hallow Home already ships
        public string HowLong
        {
            get
            {
                if (End == null) return Kind == "ring" ? "a press" : "-";
                var s = Timeline.Duration(End.Value - Start);
                return Ongoing ? s + " so far" : StartedBefore ? "at least " + s : s;
            }
        }
    }

    public static class Timeline
    {
        public static readonly string[][] Ranges = { new[] { "today", "Today" }, new[] { "24h", "Last 24 h" }, new[] { "7d", "7 days" } };
        public static string RangeId(string s) { return s == "24h" || s == "7d" ? s : "today"; }
        public static DateTime RangeStart(string range, DateTime now)
        {
            range = RangeId(range);
            return range == "7d" ? now.AddDays(-7) : range == "24h" ? now.AddHours(-24) : now.Date;
        }
        // how often an open page refreshes, and the least time between two requests for the same camera and range
        public static TimeSpan Refresh(string range) { return RangeId(range) == "7d" ? TimeSpan.FromMinutes(5) : TimeSpan.FromMinutes(1); }
        public static readonly TimeSpan MinGap = TimeSpan.FromSeconds(15);

        static readonly Regex PersonWords = new Regex("\\b(person|people|human|someone)\\b", RegexOptions.Compiled);
        static readonly Regex RingWords = new Regex("\\b(doorbell|ding|ring|ringing|chime|button pressed|press)\\b", RegexOptions.Compiled);
        static readonly Regex MotionWords = new Regex("\\b(motion|movement|moving)\\b", RegexOptions.Compiled);
        // what kind of camera events an entity gives, or null when it doesn't look like one
        public static string KindOf(Entity e)
        {
            if (e == null) return null; var w = e.Words; var dc = e.DeviceClass;
            if (e.Domain == "image") return "image";
            if (e.Domain == "event") { if (dc == "doorbell" || RingWords.IsMatch(w)) return "ring"; if (dc == "motion" || MotionWords.IsMatch(w)) return "motion"; if (PersonWords.IsMatch(w)) return "person"; return null; }
            if (e.Domain != "binary_sensor") return null;
            if (PersonWords.IsMatch(w)) return "person";
            if (RingWords.IsMatch(w)) return "ring";
            if (dc == "motion" || dc == "occupancy" || dc == "moving" || dc == "presence" || MotionWords.IsMatch(w)) return "motion";
            return null;
        }
        // camera.front_door -> "front_door"; camera.granary_feeder_camera -> "granary_feeder"
        public static string Base(Entity cam)
        {
            var b = cam.Id.Substring(cam.Id.IndexOf('.') + 1);
            foreach (var suf in new[] { "_camera", "_cam", "_live", "_stream", "_snapshot", "_sub", "_main" }) if (b.EndsWith(suf) && b.Length > suf.Length) { b = b.Substring(0, b.Length - suf.Length); break; }
            return b;
        }
        static bool Belongs(Entity cam, string camBase, Entity e)
        {
            var obj = e.Id.Substring(e.Id.IndexOf('.') + 1);
            if (obj == camBase || obj.StartsWith(camBase + "_")) return true;
            var label = (cam.Name ?? "").Trim().ToLowerInvariant();
            var name = (e.Name ?? "").Trim().ToLowerInvariant();
            return label.Length >= 3 && name.StartsWith(label + " ");
        }
        // the entities that could go on a camera's timeline (for "Change..."): every event-like sensor, the camera's own first
        public static List<Entity> Candidates(Entity cam, IEnumerable<Entity> all)
        {
            var b = Base(cam);
            return all.Where(e => e.Id != cam.Id && KindOf(e) != null).OrderBy(e => Belongs(cam, b, e) ? 0 : 1).ThenBy(e => e.Label).ToList();
        }
        // the sensors on a camera's timeline: found by name, plus what you added, minus what you took off; the camera itself last
        public static List<CamSensor> SensorsFor(Entity cam, IEnumerable<Entity> all, HomeSettings s)
        {
            var list = all.ToList(); var b = Base(cam);
            var links = s == null || s.CameraLinks == null ? new List<CameraLink>() : s.CameraLinks.Where(l => l.Camera == cam.Id).ToList();
            var r = new List<CamSensor>();
            foreach (var e in list.Where(x => x.Id != cam.Id && KindOf(x) != null).OrderBy(x => x.Id))
            {
                var l = links.FirstOrDefault(x => x.Entity == e.Id);
                bool auto = Belongs(cam, b, e);
                if (l != null ? l.On : auto) r.Add(new CamSensor { Entity = e, Kind = KindOf(e), Manual = l != null });
            }
            r.Add(new CamSensor { Entity = cam, Kind = "offline" });
            return r;
        }
        public static string SensorSummary(List<CamSensor> l)
        {
            var named = l.Where(x => x.Kind != "offline" && x.Kind != "image").Select(x => x.Entity.Label).ToList();
            var img = l.FirstOrDefault(x => x.Kind == "image");
            if (named.Count == 0) return "the camera's own offline times only - no motion, person or doorbell sensor goes with it" + (img != null ? " (the picture " + img.Entity.Label + " does)" : "");
            return string.Join(", ", named) + (img != null ? ", the picture " + img.Entity.Label : "") + ", and the camera's own offline times";
        }

        // ---------------- the history API's JSON -> per entity, its changes (oldest first)
        public class Change { public string State; public DateTime When; }
        static readonly JavaScriptSerializer js = new JavaScriptSerializer { MaxJsonLength = 64 * 1024 * 1024 };
        public static Dictionary<string, List<Change>> ParseHistory(string json)
        {
            var r = new Dictionary<string, List<Change>>();
            var outer = js.DeserializeObject(json ?? "") as object[];
            if (outer == null) throw new FormatException("Your smart-home hub didn't send a history list.");
            foreach (var o in outer)
            {
                var arr = o as object[]; if (arr == null || arr.Length == 0) continue;
                string id = null; var l = new List<Change>();
                foreach (var x in arr)
                {
                    var d = x as Dictionary<string, object>; if (d == null) continue; object v;
                    if (id == null && d.TryGetValue("entity_id", out v) && Ha.ValidEntityId(v as string)) id = (string)v;
                    string t = d.TryGetValue("last_changed", out v) ? v as string : null;
                    if (t == null && d.TryGetValue("last_updated", out v)) t = v as string;
                    var when = Entity.Time(t); if (when == null) continue;
                    l.Add(new Change { State = d.TryGetValue("state", out v) && v != null ? Convert.ToString(v, CultureInfo.InvariantCulture) : null, When = when.Value });
                }
                if (id == null) continue;
                List<Change> have; if (r.TryGetValue(id, out have)) have.AddRange(l); else r[id] = l;
            }
            foreach (var k in r.Keys.ToList()) r[k] = r[k].OrderBy(c => c.When).ToList();
            return r;
        }

        static bool IsOn(string s) { return s == "on" || s == "detected" || s == "true" || s == "open"; }
        static bool Offline(string s) { return s == "unavailable"; }
        // the events of one camera between start and now, newest first
        public static List<CamEvent> Build(Dictionary<string, List<Change>> hist, List<CamSensor> sensors, DateTime start, DateTime now)
        {
            var r = new List<CamEvent>();
            foreach (var s in sensors)
            {
                List<Change> ch; if (!hist.TryGetValue(s.Id, out ch) || ch.Count == 0) continue;
                if (s.Kind == "image") continue;
                if (s.Entity.Domain == "event")
                {
                    // each change is one press; the state is the press's own time (the first entry may be an older press)
                    string last = null;
                    foreach (var c in ch)
                    {
                        if (c.State == last) continue; last = c.State;
                        if (c.State == null || c.State == "unavailable" || c.State == "unknown") continue;
                        var at = Entity.Time(c.State) ?? c.When;
                        if (at < start || at > now.AddMinutes(1)) continue;
                        r.Add(new CamEvent { Start = at, Kind = s.Kind, Sensor = s.Entity.Label, SensorId = s.Id });
                    }
                    continue;
                }
                Func<string, bool> on = s.Kind == "offline" ? (Func<string, bool>)Offline : IsOn;
                DateTime? since = null; bool before = false;
                foreach (var c in ch)
                {
                    var t = c.When < start ? start : c.When;
                    if (on(c.State)) { if (since == null) { since = t; before = c.When <= start; } }
                    else if (since != null)
                    {
                        if (t > since.Value || s.Kind != "offline") r.Add(new CamEvent { Start = since.Value, End = t, StartedBefore = before, Kind = s.Kind, Sensor = s.Entity.Label, SensorId = s.Id });
                        since = null; before = false;
                    }
                }
                if (since != null) r.Add(new CamEvent { Start = since.Value, End = now > since.Value ? now : since.Value, Ongoing = true, StartedBefore = before, Kind = s.Kind, Sensor = s.Entity.Label, SensorId = s.Id });
            }
            r = r.OrderByDescending(e => e.Start).ThenBy(e => e.Kind).ToList();
            // the one picture the hub keeps (an image entity's latest), on the event it belongs to
            foreach (var img in sensors.Where(x => x.Kind == "image" && x.Entity.Available))
            {
                var at = Entity.Time(img.Entity.State); if (at == null) continue;
                var ev = r.Where(e => e.Kind != "offline" && Math.Abs((e.Start - at.Value).TotalSeconds) <= 90).OrderBy(e => Math.Abs((e.Start - at.Value).TotalSeconds)).FirstOrDefault();
                if (ev != null && ev.Thumb == null) ev.Thumb = img.Id;
            }
            return r;
        }

        public static string Duration(TimeSpan t)
        {
            if (t.TotalSeconds < 1) return "under 1 s";
            if (t.TotalSeconds < 60) return (int)t.TotalSeconds + " s";
            if (t.TotalMinutes < 10) { int m = (int)t.TotalMinutes, sec = t.Seconds; return m + " min" + (sec > 0 ? " " + sec + " s" : ""); }
            if (t.TotalMinutes < 60) return (int)Math.Round(t.TotalMinutes) + " min";
            if (t.TotalHours < 48) { int h = (int)t.TotalHours, m = t.Minutes; return h + " h" + (m > 0 ? " " + m + " min" : ""); }
            return (int)t.TotalDays + " days";
        }
        public static string DayLabel(DateTime d, DateTime now)
        {
            if (d.Date == now.Date) return "Today";
            if (d.Date == now.Date.AddDays(-1)) return "Yesterday";
            return d.ToString("dddd d MMM", CultureInfo.InvariantCulture);
        }
        public static string Count(List<CamEvent> l)
        {
            if (l.Count == 0) return "nothing";
            var parts = new List<string>();
            foreach (var k in new[] { "motion", "person", "ring", "offline" })
            {
                int n = l.Count(e => e.Kind == k); if (n == 0) continue;
                parts.Add(n + " " + (k == "motion" ? "motion" : k == "person" ? (n == 1 ? "person" : "people") : k == "ring" ? (n == 1 ? "ring" : "rings") : "offline"));
            }
            return string.Join(", ", parts);
        }
    }

    // the timelines already fetched (per camera, range and sensor set), so opening a camera again doesn't ask the hub again
    public class TimelineStore
    {
        public class Entry
        {
            public string Camera, Range, Key; public List<CamEvent> Events = new List<CamEvent>();
            public DateTime? Fetched, Asked; public string Error; public bool Loading; public int Requests;
        }
        readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();
        public static string KeyOf(string camera, string range, List<CamSensor> sensors) { return camera + "|" + Timeline.RangeId(range) + "|" + string.Join(",", sensors.Select(s => s.Id)); }
        public Entry Get(string camera, string range, List<CamSensor> sensors)
        {
            var k = KeyOf(camera, range, sensors); Entry e;
            if (!entries.TryGetValue(k, out e)) { e = new Entry { Camera = camera, Range = Timeline.RangeId(range), Key = k }; entries[k] = e; }
            if (entries.Count > 60) foreach (var old in entries.Values.Where(x => !x.Loading && x != e).OrderBy(x => x.Asked ?? DateTime.MinValue).Take(entries.Count - 60).ToList()) entries.Remove(old.Key);
            return e;
        }
        // time to ask the hub? never while a request runs, never twice within MinGap, else when it's older than the refresh
        public static bool Due(Entry e, DateTime now, bool force)
        {
            if (e.Loading) return false;
            if (e.Asked != null && now - e.Asked.Value < Timeline.MinGap) return false;
            if (force || e.Fetched == null) return true;
            return now - e.Fetched.Value >= Timeline.Refresh(e.Range);
        }
        public int Count { get { return entries.Count; } }
    }
}
