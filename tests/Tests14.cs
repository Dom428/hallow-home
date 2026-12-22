// Hallow Home 1.4 tests: the camera event timeline (which sensors go with a camera, Home Assistant's history JSON - made up here -
// turned into events, the one kept picture, the cache and refresh limits, and the camera page against the stand-in Home
// Assistant's history API), and "away" told over the pipe (the rule, the settings, and the pipe of a test copy in HomeTests.cs).
// Nothing here talks to a real Home Assistant: the stand-in runs on localhost with made-up history.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FakeHa = HallowHome.DemoHa;

namespace HallowHome.Tests
{
    public static partial class Run
    {
        static readonly DateTime T0 = new DateTime(2026, 12, 22, 16, 20, 0);
        static string U(DateTime local) { return local.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.ffffff+00:00"); }

        static void TimelineUnitTests()
        {
            // ---- what kind of camera events an entity gives
            Ok(Timeline.KindOf(E("binary_sensor.front_door_motion", "off", "Front Door Motion", "device_class", "motion")) == "motion", "kind: a motion sensor");
            Ok(Timeline.KindOf(E("binary_sensor.hall_occupancy", "off", "Hall", "device_class", "occupancy")) == "motion", "kind: occupancy counts as motion");
            Ok(Timeline.KindOf(E("binary_sensor.front_door_person", "off", "Front Door Person")) == "person" && Timeline.KindOf(E("binary_sensor.porch_person_detected", "off", "Porch", "device_class", "motion")) == "person", "kind: person detection (by name, even with device_class motion)");
            Ok(Timeline.KindOf(E("event.front_door_doorbell", "2026-12-22T10:00:00+00:00", "Front Door Doorbell", "device_class", "doorbell")) == "ring" && Timeline.KindOf(E("binary_sensor.porch_ding", "off", "Porch Ding")) == "ring", "kind: a doorbell (event entity or ding sensor)");
            Ok(Timeline.KindOf(E("image.front_door_last_event", "x", "Front Door Last event")) == "image", "kind: an image entity (the one kept picture)");
            Ok(Timeline.KindOf(E("binary_sensor.granary_smart_camera_feeder_food_low", "off", "Granary Smart Camera Feeder Food low", "device_class", "problem")) == null
                && Timeline.KindOf(E("sensor.front_door_motion_count", "3", "x")) == null && Timeline.KindOf(E("event.remote_button", "x", "Remote button")) == null, "kind: problems, sensors and other events aren't camera events");
            // ---- which sensors go with which camera
            var ents = FakeData.Entities(T0); var byId = ById(ents); var s = NewSettings();
            Func<string, string> ids = cam => string.Join(",", Timeline.SensorsFor(byId[cam], ents, s).Select(x => x.Id + ":" + x.Kind));
            Ok(ids("camera.front_door") == "binary_sensor.front_door_motion:motion,binary_sensor.front_door_person:person,event.front_door_doorbell:ring,image.front_door_last_event:image,camera.front_door:offline", "Front Door: its motion, person, doorbell, picture - and itself for offline (" + ids("camera.front_door") + ")");
            Ok(ids("camera.living_room") == "binary_sensor.living_room_motion:motion,camera.living_room:offline", "Living Room: its motion sensor");
            Ok(ids("camera.garage") == "camera.garage:offline" && ids("camera.granary_smart_camera_feeder_camera") == "camera.granary_smart_camera_feeder_camera:offline", "Garage and the feeder camera: only their offline times (the feeder's food-low sensor isn't a camera event)");
            Ok(Timeline.Base(byId["camera.granary_smart_camera_feeder_camera"]) == "granary_smart_camera_feeder" && Timeline.Base(E("camera.porch_cam", "idle", "Porch")) == "porch", "a camera's base name drops _camera / _cam");
            Ok(Timeline.SensorsFor(E("camera.porch_cam", "idle", "Porch"), new[] { E("binary_sensor.porch_motion", "off", "Porch Motion", "device_class", "motion"), E("binary_sensor.porch_light_motion", "off", "Porch Light Motion", "device_class", "motion"), E("binary_sensor.yard", "off", "Porch Sound", "device_class", "motion") }, s).Count == 4, "found by entity id prefix and by the camera's friendly name");
            s.CameraLinks.Add(new CameraLink { Camera = "camera.front_door", Entity = "binary_sensor.living_room_motion", On = true });
            s.CameraLinks.Add(new CameraLink { Camera = "camera.front_door", Entity = "binary_sensor.front_door_person", On = false });
            var picked = Timeline.SensorsFor(byId["camera.front_door"], ents, s);
            Ok(picked.Any(x => x.Id == "binary_sensor.living_room_motion" && x.Manual) && !picked.Any(x => x.Id == "binary_sensor.front_door_person"), "picked by hand: a sensor added, another taken off");
            Ok(Timeline.Candidates(byId["camera.front_door"], ents).First().Id.Contains("front_door") && Timeline.Candidates(byId["camera.front_door"], ents).Last().Id == "binary_sensor.living_room_motion" && Timeline.Candidates(byId["camera.front_door"], ents).Count == 5, "Change...: every event-like sensor, this camera's own first");
            s.CameraLinks.Add(null); s.CameraLinks.Add(new CameraLink { Camera = "BAD", Entity = "x" }); s.Fix();
            Ok(s.CameraLinks.Count == 2, "bad links are dropped when settings load");

            // ---- Home Assistant's history JSON (made up, in the shape minimal_response + no_attributes gives)
            var json = "[[{\"entity_id\":\"binary_sensor.front_door_motion\",\"state\":\"on\",\"last_changed\":\"" + U(T0.Date) + "\"}," +
                "{\"state\":\"off\",\"last_changed\":\"" + U(T0.Date.AddMinutes(2)) + "\"}," +
                "{\"state\":\"on\",\"last_changed\":\"" + U(T0.Date.AddHours(9)) + "\"}," +
                "{\"state\":\"unavailable\",\"last_changed\":\"" + U(T0.Date.AddHours(9).AddSeconds(45)) + "\"}," +
                "{\"state\":\"off\",\"last_changed\":\"" + U(T0.Date.AddHours(9).AddMinutes(1)) + "\"}," +
                "{\"state\":\"on\",\"last_changed\":\"" + U(T0.AddMinutes(-3)) + "\"}," +
                "{\"state\":\"off\"}, 42, null]," +
                "[{\"entity_id\":\"event.front_door_doorbell\",\"state\":\"" + U(T0.AddDays(-3)) + "\",\"last_changed\":\"" + U(T0.Date) + "\"}," +
                "{\"state\":\"" + U(T0.Date.AddHours(12).AddSeconds(5)) + "\",\"last_changed\":\"" + U(T0.Date.AddHours(12).AddSeconds(5)) + "\"}," +
                "{\"state\":\"unavailable\",\"last_changed\":\"" + U(T0.Date.AddHours(13)) + "\"}," +
                "{\"state\":\"" + U(T0.Date.AddHours(14)) + "\",\"last_updated\":\"" + U(T0.Date.AddHours(14)) + "\"}]," +
                "[{\"entity_id\":\"camera.front_door\",\"state\":\"streaming\",\"last_changed\":\"" + U(T0.Date) + "\"}," +
                "{\"state\":\"unavailable\",\"last_changed\":\"" + U(T0.Date.AddHours(3)) + "\"},{\"state\":\"streaming\",\"last_changed\":\"" + U(T0.Date.AddHours(3).AddMinutes(20)) + "\"}]," +
                "[{\"state\":\"on\",\"last_changed\":\"" + U(T0) + "\"}], [], {\"x\":1}]";
            var h = Timeline.ParseHistory(json);
            Ok(h.Count == 3 && h["binary_sensor.front_door_motion"].Count == 6 && h["event.front_door_doorbell"].Count == 4 && h["camera.front_door"].Count == 3, "history parses: 3 entities, entries without a time or entity skipped (" + string.Join(",", h.Select(kv => kv.Key + "=" + kv.Value.Count)) + ")");
            Ok(Math.Abs((h["camera.front_door"][1].When - T0.Date.AddHours(3)).TotalSeconds) < 1, "UTC times become local time");
            try { Timeline.ParseHistory("{\"message\":\"no\"}"); Ok(false, "an object instead of a list throws"); } catch (FormatException) { Ok(true, "history: an object instead of a list throws"); }
            var sensors = Timeline.SensorsFor(byId["camera.front_door"], ents, NewSettings());
            var ev = Timeline.Build(h, sensors, T0.Date, T0);
            Ok(ev.Count == 6, "6 events: 3 motion, 2 presses, 1 offline (" + ev.Count + ")");
            Ok(ev.Zip(ev.Skip(1), (a, b) => a.Start >= b.Start).All(x => x), "newest first");
            var first = ev[0];
            Ok(first.Kind == "motion" && first.Ongoing && first.HowLong == "3 min so far" && first.Start == T0.AddMinutes(-3), "still on now: ongoing, \"3 min so far\"");
            var early = ev.Last();
            Ok(early.Kind == "motion" && early.StartedBefore && early.Start == T0.Date && early.HowLong == "at least 2 min", "on at the start of the range: \"at least 2 min\", began earlier");
            var nine = ev.First(x => x.Start == T0.Date.AddHours(9));
            Ok(nine.Kind == "motion" && nine.Length == TimeSpan.FromSeconds(45) && nine.HowLong == "45 s", "on -> unavailable ends the motion: 45 s");
            var rings = ev.Where(x => x.Kind == "ring").ToList();
            Ok(rings.Count == 2 && rings.All(x => x.End == null && x.HowLong == "a press" && x.What == "Doorbell rang") && rings.Any(x => x.Start == T0.Date.AddHours(12).AddSeconds(5)), "doorbell presses: the press's own time, \"a press\"; the older press from before the range isn't counted");
            var off = ev.Single(x => x.Kind == "offline");
            Ok(off.Start == T0.Date.AddHours(3) && off.Length == TimeSpan.FromMinutes(20) && off.What == "Camera offline" && off.HowLong == "20 min", "the camera's own unavailable -> back: offline for 20 min");
            // the one kept picture: on the event within 90 s of the image's time, nowhere else
            var img = byId["image.front_door_last_event"]; var oldState = img.State;
            img.State = U(T0.Date.AddHours(9).AddSeconds(30)); ev = Timeline.Build(h, sensors, T0.Date, T0);
            Ok(ev.Count(x => x.Thumb != null) == 1 && ev.Single(x => x.Thumb != null).Start == T0.Date.AddHours(9), "the hub's kept picture goes on the event it belongs to (30 s after its start)");
            img.State = U(T0.Date.AddHours(10)); ev = Timeline.Build(h, sensors, T0.Date, T0);
            Ok(ev.All(x => x.Thumb == null), "...and on no event when it's from another time - never a made-up picture");
            img.State = oldState;
            ev = Timeline.Build(h, Timeline.SensorsFor(byId["camera.garage"], ents, NewSettings()), T0.Date, T0);
            Ok(ev.Count == 0, "the garage's timeline doesn't show the front door's events");
            Ok(Timeline.Count(Timeline.Build(h, sensors, T0.Date, T0)) == "3 motion, 2 rings, 1 offline" && Timeline.Count(new List<CamEvent>()) == "nothing", "the summary: " + Timeline.Count(Timeline.Build(h, sensors, T0.Date, T0)));
            Ok(Timeline.Duration(TimeSpan.FromSeconds(0.4)) == "under 1 s" && Timeline.Duration(TimeSpan.FromSeconds(95)) == "1 min 35 s" && Timeline.Duration(TimeSpan.FromMinutes(12)) == "12 min" && Timeline.Duration(TimeSpan.FromMinutes(75)) == "1 h 15 min" && Timeline.Duration(TimeSpan.FromHours(50)) == "2 days", "durations in words");
            Ok(Timeline.DayLabel(T0, T0) == "Today" && Timeline.DayLabel(T0.AddDays(-1), T0) == "Yesterday" && Timeline.DayLabel(T0.AddDays(-2), T0) == "Sunday 20 Dec", "day headings");
            // ranges
            Ok(Timeline.RangeStart("today", T0) == T0.Date && Timeline.RangeStart("24h", T0) == T0.AddHours(-24) && Timeline.RangeStart("7d", T0) == T0.AddDays(-7) && Timeline.RangeId("junk") == "today", "today / last 24 h / 7 days");
            // the request: documented path and parameters, only valid entity ids, never empty
            var p = Ha.HistoryPath(new DateTime(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc), new DateTime(2026, 12, 22, 16, 20, 0, DateTimeKind.Utc), new[] { "binary_sensor.front_door_motion", "BAD id", "camera.front_door", "camera.front_door" });
            Ok(p == "/api/history/period/2026-12-22T00%3A00%3A00%2B00%3A00?filter_entity_id=binary_sensor.front_door_motion,camera.front_door&end_time=2026-12-22T16%3A20%3A00%2B00%3A00&minimal_response&no_attributes", "history request: " + p);
            try { Ha.HistoryPath(DateTime.UtcNow, DateTime.UtcNow, new[] { "nope" }); Ok(false, "no valid entity: refused"); } catch (HaException) { Ok(true, "no valid entity: no request"); }
            // ---- the cache and the refresh limits
            var st = new TimelineStore(); var sens = Timeline.SensorsFor(byId["camera.front_door"], ents, NewSettings());
            var e1 = st.Get("camera.front_door", "today", sens);
            Ok(TimelineStore.Due(e1, T0, false), "never fetched: ask the hub");
            e1.Loading = true; e1.Asked = T0; Ok(!TimelineStore.Due(e1, T0.AddMinutes(5), true), "a request is running: never a second one");
            e1.Loading = false; e1.Fetched = T0;
            Ok(!TimelineStore.Due(e1, T0.AddSeconds(30), false) && !TimelineStore.Due(e1, T0.AddSeconds(10), true), "kept for a minute; even Refresh waits 15 s");
            Ok(TimelineStore.Due(e1, T0.AddSeconds(20), true) && TimelineStore.Due(e1, T0.AddSeconds(61), false), "Refresh after 15 s; by itself after a minute");
            var e7 = st.Get("camera.front_door", "7d", sens); e7.Fetched = e7.Asked = T0;
            Ok(!TimelineStore.Due(e7, T0.AddMinutes(4), false) && TimelineStore.Due(e7, T0.AddMinutes(5), false), "7 days: refreshed every 5 minutes");
            Ok(st.Get("camera.front_door", "today", sens) == e1 && st.Get("camera.front_door", "today", sens.Take(2).ToList()) != e1, "the same camera, range and sensors share one kept timeline; other sensors get their own");
            // ---- the made-up history the stand-in serves: it parses, and matches the made-up events
            var start = T0.AddDays(-7); var fj = FakeData.HistoryJson(T0, start, T0, sens.Select(x => x.Id));
            var fe = Timeline.Build(Timeline.ParseHistory(fj), sens, start, T0);
            var want = FakeData.CameraEvents(T0).Count(x => ((string)x[0]).Contains("front_door") && (DateTime)x[1] >= start);
            Ok(fe.Count == want && fe.Any(x => x.Thumb != null), "the stand-in's week: " + fe.Count + " front-door events (" + want + " made up), the latest motion has the kept picture");
        }

        static void AwayUnitTests()
        {
            string src;
            Ok(!AwayRule.Decide(null, false, null, out src) && src == "none", "nothing says away: home (\"none\")");
            Ok(AwayRule.Decide(null, false, true, out src) && src == "people" && !AwayRule.Decide(null, false, false, out src) && src == "people", "automatic: HA's person entities decide (as before)");
            Ok(AwayRule.Decide(null, true, false, out src) && src == "switch", "\"I'm away\" wins over someone's person entity being home (as before)");
            Ok(AwayRule.Decide("on", false, false, out src) && src == "pipe", "another app's \"away on\" wins");
            Ok(!AwayRule.Decide("off", true, true, out src) && src == "pipe", "...and its \"away off\" means home, whatever the rest says");
            Ok(AwayRule.Describe(true, "pipe", "Places", T0.AddMinutes(-5), T0).StartsWith("Away - Places said so at 16:15") && AwayRule.Describe(false, "pipe", null, null, T0).Contains("another Hallow app"), "the words on the Alerts page say who said it");
            Ok(HomeSettings.AwayName("Places") == "Places" && HomeSettings.AwayName("  Hallow   Remote ") == "Hallow Remote" && HomeSettings.AwayName("a;b") == null && HomeSettings.AwayName(new string('x', 40)) == null && HomeSettings.AwayName("") == null, "the \"from\" name: short and plain only");
            var s = NewSettings(); Ok(s.AwayOverride == null, "by default: automatic (nothing changes for anyone who never uses the pipe)");
            s.AwayOverride = "maybe"; s.AwayBy = "Places"; s.AwaySince = "x"; s.Fix();
            Ok(s.AwayOverride == null && s.AwayBy == null && s.AwaySince == null, "a bad saved override is dropped");
            s.AwayOverride = "on"; s.AwayBy = "<script>"; s.Fix(); Ok(s.AwayOverride == "on" && s.AwayBy == null, "a bad saved name is dropped, the override kept");
        }

        // ---------------- the camera page's timeline against the stand-in's history API (fetch on opening, cache, refresh while open)
        static void TimelineAppTests(Application app, FakeHa ha)
        {
            var st0 = HomeSettings.Load(); st0.HaUrl = ha.Url; st0.TimelineRange = "7d"; st0.StreamMode = "mjpeg"; st0.Save(); SecretStore.Set(SecretStore.Token, ha.Token);
            var c = new Controller(true);
            try
            {
                Ok(PumpUntil(() => c.Connected, 10000), "timeline: the app connects to the stand-in");
                var baseNow = DateTime.Now; c.Now = () => baseNow;   // the clock is moved by the test, never waited for
                var h0 = ha.HistoryRequests;
                var w = new MainWindow(c); OffScreen(w); w.Show(); w.ShowCamera("camera.front_door");
                Ok(c.OpenTimeline == "camera.front_door", "the camera page's timeline is the open one");
                var e = c.CameraTimeline(c.Entities["camera.front_door"], false, false);
                Ok(PumpUntil(() => e.Fetched != null && !e.Loading, 8000) && ha.HistoryRequests == h0 + 1, "opening the camera page asks the hub's history once (" + (ha.HistoryRequests - h0) + ")");
                var q = ha.LastHistoryQuery ?? "";
                Ok(q.StartsWith("/api/history/period/") && q.Contains("filter_entity_id=binary_sensor.front_door_motion,binary_sensor.front_door_person,event.front_door_doorbell,camera.front_door&") && q.Contains("&minimal_response&no_attributes") && q.Contains("end_time=") && !q.Contains("image."), "the request: " + q);
                PumpUntil(() => All<TextBlock>(w).Any(t => TextOf(t).StartsWith("Doorbell rang")), 3000);
                var texts = All<TextBlock>(w).Select(TextOf).ToList();
                Ok(texts.Any(t => t.StartsWith("Motion")) && texts.Any(t => t.StartsWith("Person seen")) && texts.Any(t => t.StartsWith("Doorbell rang")) && texts.Any(t => t.StartsWith("Camera offline")) && texts.Any(t => t.StartsWith("YESTERDAY")), "the page lists motion, people, rings and the offline time, by day (" + string.Join(" / ", new[] { "Motion", "Person seen", "Doorbell rang", "Camera offline", "YESTERDAY" }.Where(k => !texts.Any(t => t.StartsWith(k)))) + " missing; " + e.Events.Count + " events)");
                Ok(texts.Any(t => t.StartsWith("Pictures: your hub keeps only the latest event's picture")), "it says honestly which pictures the hub keeps");
                Ok(PumpUntil(() => ha.ImageRequests >= 1 && All<Border>(w).Any(b => b.Background is ImageBrush && (b.ToolTip as string) == "The picture your hub kept for this event"), 6000), "the kept picture is fetched (image_proxy) and shown on its event");
                var imgs = ha.ImageRequests;
                w.ShowCamera("camera.front_door"); Click(w, "All cameras"); w.ShowCamera("camera.front_door"); Pump(1200);
                Ok(ha.HistoryRequests == h0 + 1 && ha.ImageRequests == imgs, "page rebuilds and reopening within the minute use what's kept: no new request");
                Click(w, "Refresh"); Pump(500);
                Ok(ha.HistoryRequests == h0 + 1, "Refresh within 15 s: still no new request (it says so)");
                // refresh while open: 7 days refresh every 5 minutes (the clock is moved, not waited for)
                c.Now = () => baseNow.AddMinutes(6);
                Ok(PumpUntil(() => ha.HistoryRequests == h0 + 2, 6000), "open for 5 minutes (7 days): refreshed by itself once");
                Pump(3500); Ok(ha.HistoryRequests == h0 + 2, "...and not again straight away");
                // a sensor on the timeline changes (live): fetched again soon - after the 15 s gap
                c.Now = () => baseNow.AddMinutes(6).AddSeconds(20);
                ha.Set("binary_sensor.front_door_motion", "on");
                Ok(PumpUntil(() => ha.HistoryRequests == h0 + 3, 7000), "motion now (WebSocket): the timeline is fetched again");
                Ok(PumpUntil(() => All<TextBlock>(w).Any(t => TextOf(t).Contains("still going")), 4000), "...and shows the motion that's still going");
                ha.Set("binary_sensor.front_door_motion", "off");
                // the hub fails: an honest note, the events read before stay
                c.Now = () => baseNow.AddMinutes(12); ha.FailHistory = 1;
                Ok(PumpUntil(() => ha.HistoryRequests >= h0 + 4 && e.Error != null && !e.Loading, 7000), "the history request fails (500): " + e.Error);
                Pump(300); texts = All<TextBlock>(w).Select(TextOf).ToList();
                Ok(e.Events.Count > 0 && texts.Any(t => t.Contains("Showing what was read before")) && texts.Any(t => t.StartsWith("Motion")), "...the error is shown, with the events read before");
                var h4 = ha.HistoryRequests; Pump(3500);
                Ok(ha.HistoryRequests == h4, "a failure waits for the next refresh too - no hammering");
                // hidden, or a game: nothing is fetched
                w.SetPaused(true); c.Now = () => baseNow.AddMinutes(30); Pump(3500);
                Ok(c.OpenTimeline == null && ha.HistoryRequests == h4, "window hidden: no requests");
                w.SetPaused(false); Ok(PumpUntil(() => ha.HistoryRequests == h4 + 1, 6000), "shown again: brought up to date");
                c.SetGame("Delta Force"); c.Now = () => baseNow.AddMinutes(45); Pump(3500);
                Ok(c.OpenTimeline == null && ha.HistoryRequests == h4 + 1 && All<TextBlock>(w).Any(t => TextOf(t).StartsWith("Motion")), "during a game: nothing is fetched, the kept timeline still shows");
                c.SetGame(null); Pump(1500);   // back from the game: brought up to date first
                // a sensor picked by hand: its own timeline (and request); back to automatic
                var h5 = ha.HistoryRequests; c.SetCameraLink("camera.front_door", "binary_sensor.living_room_motion", true);
                Ok(PumpUntil(() => ha.HistoryRequests == h5 + 1, 6000) && (ha.LastHistoryQuery ?? "").Contains("binary_sensor.living_room_motion"), "a sensor added by hand is asked about too");
                Ok(c.S.CameraLinks.Count == 1 && HomeSettings.Load().CameraLinks.Count == 1, "...and remembered in settings");
                c.SetCameraLink("camera.front_door", null, null); Ok(c.S.CameraLinks.Count == 0 && !c.CameraSensors(c.Entities["camera.front_door"]).Any(x => x.Id == "binary_sensor.living_room_motion"), "Automatic: back to the sensors named like the camera");
                // today / 24 h chips
                var chip = All<System.Windows.Controls.Primitives.ToggleButton>(w).First(b => (b.Content as string) == "Last 24 h"); chip.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent)); Ok(c.S.TimelineRange == "24h", "the range chips switch it (Last 24 h)");
                w.Close(); Pump(200);
                Ok(c.OpenTimeline == null, "closed: no timeline open");
            }
            finally { c.Now = () => DateTime.Now; c.Detach(); var st = HomeSettings.Load(); st.TimelineRange = "today"; st.StreamMode = "auto"; st.CameraLinks.Clear(); st.Save(); }
        }
    }
}
