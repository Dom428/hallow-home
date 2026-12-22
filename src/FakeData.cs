// Hallow Home - made-up devices for --snap pictures and for the fake Home Assistant in the tests. They are modelled on what the
// community Petlibro integration (HACS) and the Wyze integration / docker-wyze-bridge cameras expose, with invented names and
// values - nothing here comes from a real home, account or address.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HallowHome
{
    public static class FakeData
    {
        static string Iso(DateTime local) { return local.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.ffffff+00:00", CultureInfo.InvariantCulture); }
        static Dictionary<string, object> E(string id, string state, string name, DateTime changed, params object[] attr)
        {
            var a = new Dictionary<string, object> { { "friendly_name", name } };
            for (int i = 0; i + 1 < attr.Length; i += 2) a[(string)attr[i]] = attr[i + 1];
            return new Dictionary<string, object> { { "entity_id", id }, { "state", state }, { "attributes", a }, { "last_changed", Iso(changed) }, { "last_updated", Iso(changed) } };
        }
        // the states as Home Assistant's /api/states would send them
        public static List<Dictionary<string, object>> States(DateTime now)
        {
            var f = "granary_smart_camera_feeder"; var F = "Granary Smart Camera Feeder";
            var w = "dockstream_2_smart_fountain"; var W = "Dockstream 2 Smart Fountain";
            var next = now.Date.AddHours(now.Hour < 7 ? 7 : now.Hour < 12 ? 12 : now.Hour < 18 ? 18 : 31);
            var last = now.Date.AddHours(now.Hour >= 18 ? 18 : now.Hour >= 12 ? 12 : 7).AddSeconds(12); if (last > now) last = last.AddDays(-1);
            int meals = now.Hour >= 18 ? 3 : now.Hour >= 12 ? 2 : now.Hour >= 7 ? 1 : 0;
            var h1 = now.AddHours(-1);
            return new List<Dictionary<string, object>> {
                E("sensor." + f + "_next_feeding_time", Iso(next), F + " Next feeding", h1, "device_class", "timestamp", "grams", 10),
                E("sensor." + f + "_last_feed_time", Iso(last), F + " Last feed time", last, "device_class", "timestamp"),
                E("sensor." + f + "_today_feeding_quantity", (meals * 10).ToString(), F + " Today feeding quantity", last, "unit_of_measurement", "g", "state_class", "total_increasing"),
                E("sensor." + f + "_today_feeding_times", meals.ToString(), F + " Today feeding times", last),
                E("binary_sensor." + f + "_food_low", "off", F + " Food low", now.AddDays(-2), "device_class", "problem"),
                E("binary_sensor." + f + "_dispenser_problem", "off", F + " Dispenser problem", now.AddDays(-5), "device_class", "problem"),
                E("sensor." + f + "_remaining_desiccant_days", "18", F + " Remaining desiccant days", now.AddDays(-1), "unit_of_measurement", "days"),
                E("sensor." + f + "_battery_level", "100", F + " Battery level", now.AddDays(-1), "unit_of_measurement", "%", "device_class", "battery"),
                E("sensor." + f + "_wifi_signal", "-52", F + " Wi-Fi signal", h1, "unit_of_measurement", "dBm", "device_class", "signal_strength"),
                E("switch." + f + "_sound", "off", F + " Sound", now.AddDays(-9)),
                E("button." + f + "_manual_feed", "unknown", F + " Manual feed", now.AddDays(-9)),
                E("number." + f + "_manual_feed_quantity", "1", F + " Manual feed quantity", now.AddDays(-9), "min", 1, "max", 12, "step", 1),
                E("binary_sensor." + f + "_feeding_schedule", "on", F + " Feeding schedule", now.AddDays(-9), "feed_conv_factor", 1, "schedule", Plans(now)),
                E("binary_sensor." + f + "_today_s_feeding_schedule", "off", F + " Today's feeding schedule", now.AddDays(-1)),
                E("camera." + f + "_camera", "idle", F + " Camera", now.AddDays(-1), "access_token", "fake", "entity_picture", "/api/camera_proxy/camera." + f + "_camera?token=fake"),
                E("sensor." + w + "_today_s_water_intake", "3.52", W + " Today's water intake", now.AddMinutes(-20), "unit_of_measurement", "oz", "state_class", "total_increasing"),
                E("sensor." + w + "_water_level", "64", W + " Water level", now.AddMinutes(-20), "unit_of_measurement", "%"),
                E("sensor." + w + "_remaining_filter_days", "9", W + " Remaining filter days", now.AddDays(-1), "unit_of_measurement", "days"),
                E("sensor." + w + "_remaining_cleaning_days", "2", W + " Remaining cleaning days", now.AddDays(-1), "unit_of_measurement", "days"),
                E("sensor." + w + "_pump_status", "running", W + " Pump status", now.AddHours(-3)),
                E("sensor." + w + "_irregularities", "3", W + " Irregularities", now.AddHours(-2)),
                E("camera.front_door", "streaming", "Front Door", now.AddDays(-3), "access_token", "fake"),
                E("camera.living_room", "streaming", "Living Room", now.AddDays(-3), "access_token", "fake"),
                E("camera.backyard", "streaming", "Backyard", now.AddDays(-3), "access_token", "fake"),
                E("camera.garage", "unavailable", "Garage", now.AddMinutes(-12), "restored", true),
                E("binary_sensor.front_door_motion", "off", "Front Door Motion", now.AddMinutes(-35), "device_class", "motion"),
                E("binary_sensor.living_room_motion", "off", "Living Room Motion", now.AddMinutes(-50), "device_class", "motion"),
                // 1.4: what the camera timeline reads - a person sensor, a doorbell (an event entity: its state is the last press's
                // time) and the one "last event" picture some integrations keep (an image entity: its state is the picture's time)
                E("binary_sensor.front_door_person", "off", "Front Door Person", now.AddMinutes(-40)),
                E("event.front_door_doorbell", Iso(LastOf(now, "event.front_door_doorbell") ?? now.AddDays(-2)), "Front Door Doorbell", LastOf(now, "event.front_door_doorbell") ?? now.AddDays(-2), "device_class", "doorbell", "event_types", new object[] { "ring" }),
                E("image.front_door_last_event", Iso(LastOf(now, "binary_sensor.front_door_motion") ?? now.AddHours(-1)), "Front Door Last event", LastOf(now, "binary_sensor.front_door_motion") ?? now.AddHours(-1)),
                E("lock.front_door_lock_bolt", "unavailable", "Front Door Lock Bolt", now.AddDays(-30), "restored", true),
                E("person.sam", "home", "Sam", now.AddHours(-5)),
                E("sun.sun", "below_horizon", "Sun", now.AddHours(-4)),
                E("sensor.nas_cpu_temperature", "41", "NAS CPU temperature", now.AddMinutes(-1), "unit_of_measurement", "°C", "device_class", "temperature") };
        }
        // the feeder's plan, as the Petlibro integration's "Feeding schedule" sensor lists it (07:00 / 12:00 / 18:00, one portion each)
        public static object[] Plans(DateTime now)
        {
            var l = new List<object>();
            foreach (var p in new[] { new object[] { 101L, "Breakfast", 7 }, new object[] { 102L, "Lunch", 12 }, new object[] { 103L, "Dinner", 18 } })
                l.Add(Plan((long)p[0], (string)p[1], ((int)p[2]).ToString("00") + ":00", 1, true, new object[] { 1, 2, 3, 4, 5, 6, 7 }, now));
            return l.ToArray();
        }
        public static Dictionary<string, object> Plan(long id, string label, string time, int portions, bool enabled, object[] days, DateTime now)
        {
            var t = DateTime.ParseExact(time, "HH:mm", CultureInfo.InvariantCulture).TimeOfDay; int wd = ((int)now.DayOfWeek + 6) % 7 + 1;
            bool today = days.Length == 0 || Array.IndexOf(days, wd) >= 0 || Array.IndexOf(days, (object)wd) >= 0;
            foreach (var d in days) if (Convert.ToInt32(d) == wd) today = true;
            return new Dictionary<string, object> { { "id", id }, { "label", label }, { "time", time }, { "amount_g", portions * 10 }, { "amount_raw", portions }, { "enabled", enabled },
                { "recurring", days.Length > 0 }, { "repeat_days", days }, { "sound", false }, { "today", today }, { "state", now.TimeOfDay > t ? "dispensed" : "pending" } };
        }
        // ---- 1.4: a made-up week of camera events, and Home Assistant's history API answer for it
        // (entity, start, seconds): seconds 0 = a moment (a doorbell press), -1 = still going now
        public static List<object[]> CameraEvents(DateTime now)
        {
            var l = new List<object[]>();
            Action<string, DateTime, int> add = (id, t, sec) => { if (t <= now && (sec < 0 || t.AddSeconds(sec) <= now)) l.Add(new object[] { id, t, sec }); };
            const string fm = "binary_sensor.front_door_motion", fp = "binary_sensor.front_door_person", lm = "binary_sensor.living_room_motion";
            for (int d = 0; d <= 8; d++)
            {
                var day = now.Date.AddDays(-d); int v = d % 3;
                add(fm, day.AddHours(7).AddMinutes(42 + v), 95);
                add(fm, day.AddHours(8).AddMinutes(15), 40 + 10 * v); add(fp, day.AddHours(8).AddMinutes(15).AddSeconds(5), 30);
                add(fm, day.AddHours(12).AddMinutes(31), 190); add(fp, day.AddHours(12).AddMinutes(31).AddSeconds(20), 75);
                if (d % 2 == 0) add("event.front_door_doorbell", day.AddHours(12).AddMinutes(31).AddSeconds(40), 0);
                add(fm, day.AddHours(15).AddMinutes(43), 90);
                add(fm, day.AddHours(17).AddMinutes(58), 120); add(fp, day.AddHours(17).AddMinutes(58).AddSeconds(10), 70);
                add(fm, day.AddHours(19).AddMinutes(20 + 3 * v), 55);
                add(lm, day.AddHours(9).AddMinutes(5), 300); add(lm, day.AddHours(15).AddMinutes(25), 180); add(lm, day.AddHours(21).AddMinutes(30), 720);
                if (d == 1) { add("camera.front_door", day.AddHours(2), 360); add("camera.garage", day.AddHours(3).AddMinutes(10), 1800); }
            }
            add("camera.garage", now.AddMinutes(-12), -1);
            return l.OrderBy(x => (DateTime)x[1]).ToList();
        }
        public static DateTime? LastOf(DateTime now, string id) { var e = CameraEvents(now).LastOrDefault(x => (string)x[0] == id); return e == null ? (DateTime?)null : (DateTime)e[1]; }
        static string Calm(string id) { return id.StartsWith("camera.") ? (id.Contains("feeder") ? "idle" : "streaming") : id.StartsWith("event.") ? "unknown" : "off"; }
        // GET /api/history/period/<start>?filter_entity_id=...&minimal_response&no_attributes, as Home Assistant answers it: a list
        // per entity, oldest first; the first entry is the state at <start> (with <start> as its time) and carries the entity_id
        // extra: (entity, local time, state) changes made since (the stand-in's live changes), merged in
        public static string HistoryJson(DateTime now, DateTime start, DateTime end, IEnumerable<string> ids, IEnumerable<object[]> extra = null)
        {
            var events = CameraEvents(now); var known = new HashSet<string>(); foreach (var s in States(now)) known.Add((string)s["entity_id"]);
            var outer = new List<object>();
            foreach (var id in ids)
            {
                if (!known.Contains(id) || id.StartsWith("image.")) continue;
                var ch = new List<KeyValuePair<DateTime, string>>();
                foreach (var e in events.Where(x => (string)x[0] == id))
                {
                    var t = (DateTime)e[1]; int sec = (int)e[2];
                    if (id.StartsWith("event.")) { ch.Add(new KeyValuePair<DateTime, string>(t, Iso(t))); continue; }
                    ch.Add(new KeyValuePair<DateTime, string>(t, id.StartsWith("camera.") ? "unavailable" : "on"));
                    if (sec >= 0) ch.Add(new KeyValuePair<DateTime, string>(t.AddSeconds(sec), Calm(id)));
                }
                if (extra != null) foreach (var x in extra.Where(x => (string)x[0] == id)) ch.Add(new KeyValuePair<DateTime, string>((DateTime)x[1], (string)x[2]));
                ch = ch.OrderBy(x => x.Key).ToList();
                var before = ch.LastOrDefault(x => x.Key < start); var first = before.Value ?? Calm(id);
                var l = new List<object> { new Dictionary<string, object> { { "entity_id", id }, { "state", first }, { "last_changed", Iso(start) } } };
                foreach (var x in ch.Where(x => x.Key >= start && x.Key <= end)) l.Add(new Dictionary<string, object> { { "state", x.Value }, { "last_changed", Iso(x.Key) } });
                outer.Add(l);
            }
            return new System.Web.Script.Serialization.JavaScriptSerializer { MaxJsonLength = 32 * 1024 * 1024 }.Serialize(outer);
        }
        public static List<Entity> Entities(DateTime now) { var l = new List<Entity>(); foreach (var d in States(now)) l.Add(Entity.From(d)); return l; }
        // a week of water intake (oz) for the 7-day average
        public static History Week(DateTime now)
        {
            var h = new History(); var v = new[] { 3.9, 4.1, 3.7, 4.0, 3.6, 4.2, 3.8 };
            for (int i = 1; i <= 7; i++) h.Intake[History.Day(now.AddDays(-i))] = v[i - 1];
            return h;
        }
    }
}
