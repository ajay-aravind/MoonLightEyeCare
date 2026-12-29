namespace EyeCare.Services;

public interface IIdleDetector
{
    TimeSpan GetIdleTime();
}