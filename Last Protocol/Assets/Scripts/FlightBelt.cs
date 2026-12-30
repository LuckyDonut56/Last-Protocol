using UnityEngine;

public sealed class FlightBelt
{
    public readonly struct Contact
    {
        public readonly Vector2 position;
        public readonly int radius, seconds;
        public Contact(int x, int y, int r, int t)
        {
            position = new Vector2(x,y);
            radius = r;
            seconds = t;
        }
        public bool Threat(Vector2 ship) => (position-ship).sqrMagnitude < (radius+3)*(radius+3);
    }

    public readonly Contact[] contacts = {
        new Contact(2,-1,4,18), new Contact(-14,6,3,22), new Contact(9,9,5,30)
    };
    public bool Started { get; private set; }
    public bool Done => elapsed >= contacts[contacts.Length-1].seconds;
    public int Hull { get; private set; } = 100;
    public int Fuel { get; private set; } = 200;
    public int Energy { get; set; } = 30;
    public bool HasManeuver => moveStart >= 0;
    public bool ManeuverCompleted => HasManeuver && elapsed >= moveStart + Duration;
    public bool CourseSafe
    {
        get
        {
            if (!ManeuverCompleted) return false;
            var ship = Ship;
            foreach (var contact in contacts)
                if (contact.seconds > elapsed && contact.Threat(ship)) return false;
            return true;
        }
    }
    public const int MaxDistance = 15;
    public float ReadyIn => Mathf.Max(0, moveStart + Duration + 4 - elapsed);
    public Vector2 Ship => At(elapsed);
    const float Duration = 1.5f;
    float elapsed, moveStart = -10;
    Vector2 from, to;
    Vector2 At(float t) => Vector2.Lerp(from,to,(t-moveStart)/Duration);
    public float Remaining(int i) => contacts[i].seconds - elapsed;
    public void Scan() => Started = true;

    public bool PreviewThreat(int i, Vector2 delta)
    {
        float fraction = Mathf.Clamp01(Remaining(i) / Duration);
        return contacts[i].Threat(Ship + delta * fraction);
    }

    public string Check(Vector2 delta)
    {
        if (delta.sqrMagnitude == 0) return "Укажите ненулевое смещение.";
        if (delta.sqrMagnitude > MaxDistance * MaxDistance)
            return $"Слишком далеко. Максимум за манёвр — {MaxDistance} единиц.";
        if (!Started) return "Сначала введите scan.";
        if (Done && moveStart >= 0) return "Все астероиды позади.";
        if (ReadyIn > 0) return "Двигатели перезаряжаются.";
        if (Cost(delta) > Fuel) return "Недостаточно топлива.";
        return null;
    }

    static int Cost(Vector2 delta) => Mathf.CeilToInt(delta.magnitude / 2);

    public string Shift(Vector2 delta)
    {
        var error = Check(delta);
        if (error != null) return error;
        from = Ship;
        to = from + delta;
        moveStart = elapsed;
        Fuel -= Cost(delta);
        return null;
    }

    // Sample exactly at crossing, including when one frame spans several contacts.
    public void Tick(float dt)
    {
        if (!Started) return;
        // A late first maneuver must finish even after the last contact passes.
        if (Done)
        {
            if (moveStart >= 0 && !ManeuverCompleted) elapsed += dt;
            return;
        }
        foreach (var c in contacts)
            if (elapsed < c.seconds && elapsed + dt >= c.seconds && c.Threat(At(c.seconds)))
                Hull -= 5;
        elapsed += dt;
    }
}

