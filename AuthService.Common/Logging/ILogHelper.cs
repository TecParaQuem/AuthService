namespace AuthService.Common.Logging
{
    public interface ILogHelper<T>
    {
        void Info(string message, params object[] args);
        void Warn(string message, params object[] args);
        void Error(string message, Exception ex = null, params object[] args);
    }
}
