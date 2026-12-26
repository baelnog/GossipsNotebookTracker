namespace ChecklistTracker.CoreUtils
{
    public class CircularQueue<T>(IEnumerable<T> data) where T : notnull
    {
        private readonly T[] _queue = [.. data];
        private int _index = 0;

        public bool Any() => _queue.Length != 0;

        public T Next()
        {
            var ret = _queue[_index++];
            _index %= _queue.Length;
            return ret;
        }
    }

    public static class CircularQueueExtensions
    {
        public static CircularQueue<T> ToCircularQueue<T>(this IEnumerable<T> me) where T : notnull
        {
            return new CircularQueue<T>(me);
        }
    }
}
