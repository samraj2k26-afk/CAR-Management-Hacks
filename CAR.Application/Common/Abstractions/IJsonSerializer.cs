namespace CAR.Application.Common.Abstractions;

public interface IJsonSerializer
{
    string Serialize<T>(T value);
}
