using System;
using System.Collections;
using System.Collections.Generic;
using CrimsonVeil.Combat;
using UnityEngine;

namespace CrimsonVeil.Tests
{
    /// <summary>
    /// (v0.247.0, the user: "boss fight taky musí být hratelný ... někdy dokonce oboje pošle přímo proti sobě") Watches a
    /// boss through one of its calls, till its waves are out of its hall, and notes whatever breaks fair play
    /// (<see cref="ArenaWaves"/>): its count to the next wave running meanwhile, something of its own dropped on the hero,
    /// a blow begun while its wave is at him.
    /// </summary>
    public sealed class WaveWatch
    {
        public readonly List<string> Faults = new List<string>();
        /// <summary>When its waves were out of the hall (game time).</summary>
        public float Over { get; private set; }

        public void Fault(string what) { if (!Faults.Contains(what)) Faults.Add(what); }
        public override string ToString() => string.Join("; ", Faults);

        /// <param name="waves">what the boss's waves hold its hall with</param>
        /// <param name="state">the boss's state by name ("Walk", "...Windup")</param>
        /// <param name="timer">its count to its next wave</param>
        /// <param name="dropped">how many things of its own on the hero there are (a hook, a blade, a noose)</param>
        /// <param name="each">looked at every frame meanwhile</param>
        /// <param name="idle">(v0.248.0) the state it begins its blows from (the Reaper floats, he does not walk)</param>
        public IEnumerator Through(ArenaWaves.Schedule waves, Func<string> state, Func<float> timer, Func<int> dropped, Func<float> heroX,
                                   Action each = null, float atMost = 45f, string idle = "Walk")
        {
            float rest = timer(), end = Time.time + atMost;
            string was = state();
            bool pressed = waves.Presses(heroX());
            while (waves.Live && Time.time < end)
            {
                yield return null;
                if (!waves.Live) break;
                string now = state();
                bool pressedNow = waves.Presses(heroX());
                if (Mathf.Abs(timer() - rest) > 1e-3f) Fault($"its count to the next wave ran while this one was in the hall ({rest:0.00} -> {timer():0.00})");
                if (dropped() > 0) Fault("it dropped something of its own on the hero while its wave was in the hall");
                if (was == idle && now.EndsWith("Windup") && pressed && pressedNow) Fault($"it began {now} with its wave at the hero");
                each?.Invoke();
                was = now; pressed = pressedNow;
            }
            if (waves.Live) Fault($"its wave was not over in {atMost} s");
            Over = Time.time;
        }
    }
}
