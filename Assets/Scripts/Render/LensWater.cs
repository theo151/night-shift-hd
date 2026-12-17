using UnityEngine;

namespace NightShift
{
    /// <summary>
    /// How much rain is on the camera's glass (drawn by the grade pass). It isn't constant: now and then a gust throws
    /// water at the lens, it runs and beads, and it dries off over the next twenty seconds. Only in the open, in rain,
    /// during a shift; speed clears it faster (the slipstream), and nothing lands while you're under a roof.
    /// </summary>
    public static class LensWater
    {
        public static float Amount { get; private set; }
        static float target, nextGust = 12, gustEnd;

        public static void Tick(float dt)
        {
            bool shift = Game.I && (Game.I.state == Game.State.Drive || Game.I.state == Game.State.OnFoot);
            float open = Rain.I ? Rain.I.Openness : 0;
            float t = Time.time;
            if (!shift || open < .5f) { target = 0; nextGust = Mathf.Max(nextGust, t + 6); }
            else if (t >= nextGust) { gustEnd = t + Random.Range(5f, 11f); nextGust = gustEnd + Random.Range(18f, 45f); }
            if (shift && open >= .5f) target = t < gustEnd ? Random.Range(.75f, 1f) * open : 0;
            float speed = Game.I && Game.I.car ? Game.I.car.Speed : 0;
            // water arrives in a second or two, then dries slowly (faster at speed)
            float rate = target > Amount ? .7f : .045f + .02f * Mathf.InverseLerp(10, 40, speed);
            Amount = Mathf.MoveTowards(Amount, target, dt * rate);
        }
    }
}
