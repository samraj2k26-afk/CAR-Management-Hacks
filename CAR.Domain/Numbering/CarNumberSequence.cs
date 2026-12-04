namespace CAR.Domain.Numbering;

public sealed class CarNumberSequence
{
    public int Id { get; private set; }
    public int Year { get; private set; }
    public int LastValue { get; private set; }
    public byte[] RowVersion { get; private set; } = Array.Empty<byte>();

    private CarNumberSequence()
    {
    }

    public CarNumberSequence(int year, int lastValue)
    {
        Year = year;
        LastValue = lastValue;
    }

    public int Increment()
    {
        LastValue += 1;
        return LastValue;
    }
}
