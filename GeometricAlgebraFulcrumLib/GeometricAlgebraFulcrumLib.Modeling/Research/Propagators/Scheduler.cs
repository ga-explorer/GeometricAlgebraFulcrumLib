namespace GeometricAlgebraFulcrumLib.Modeling.Research.Propagators
{
    ///// <summary>
    ///// Single-threaded quiescence-driven scheduler.
    ///// </summary>
    //public sealed class Scheduler
    //{
    //    private readonly Queue<IPropagator> _queue = new();
    //    private readonly HashSet<IPropagator> _enqueued = new();

    //    public void Enqueue(IPropagator propagator)
    //    {
    //        if (_enqueued.Add(propagator))
    //            _queue.Enqueue(propagator);
    //    }

    //    public void Run()
    //    {
    //        while (_queue.Count > 0)
    //        {
    //            var p = _queue.Dequeue();
    //            _enqueued.Remove(p);
    //            p.Run();
    //        }
    //    }
    //}

    public sealed class Scheduler
    {
        private readonly SortedDictionary<int, Queue<IPropagator>> _queues =
            new SortedDictionary<int, Queue<IPropagator>>();

        private readonly HashSet<IPropagator> _enqueued = [];

        public void Enqueue(IPropagator propagator, int priority = 0)
        {
            if (!_enqueued.Add(propagator))
                return;

            if (!_queues.TryGetValue(priority, out var q))
            {
                q = new Queue<IPropagator>();
                _queues[priority] = q;
            }

            q.Enqueue(propagator);
        }

        public void Run()
        {
            while (_queues.Count > 0)
            {
                var highest = _queues.Keys.Min();
                var queue = _queues[highest];

                var p = queue.Dequeue();
                if (queue.Count == 0)
                    _queues.Remove(highest);

                _enqueued.Remove(p);
                p.Run();
            }
        }
    }
}
