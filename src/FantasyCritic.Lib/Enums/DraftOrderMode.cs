namespace FantasyCritic.Lib.Enums;

public class DraftOrderMode : TypeSafeEnum<DraftOrderMode>
{

    // Define values here.
    public static readonly DraftOrderMode Snake = new DraftOrderMode("Snake");
    public static readonly DraftOrderMode Linear = new DraftOrderMode("Linear");

    // Constructor is private: values are defined within this class only!
    private DraftOrderMode(string value)
        : base(value)
    {

    }

    public override string ToString() => Value;
}
