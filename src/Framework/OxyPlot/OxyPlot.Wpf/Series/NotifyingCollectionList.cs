namespace OxyPlot.Wpf
{
    using System;
    using System.Collections;
    using System.Collections.Specialized;
    using System.Linq;

    /// <summary>
    /// A live, read-only list view of a collection that notifies changes but isn't a list, which a
    /// <see cref="Series"/> takes as its ItemsSource.
    /// </summary>
    /// <remarks>
    /// XGoodFit addition. WPF's ItemsControl takes any collection as its ItemsSource. Avalonia's needs a list
    /// when the collection notifies changes, as RMC-BestFit's data series do (an <c>IList&lt;Data&gt;</c>, not
    /// an <see cref="IList"/>), and throws otherwise. A series' items are only its data, which the OxyPlot
    /// series reads from the ItemsSource each time it updates, so the series shows such a collection through
    /// this view: it reads the collection afresh each time, and passes its notifications on.
    /// </remarks>
    internal sealed class NotifyingCollectionList : IList, INotifyCollectionChanged
    {
        private readonly IEnumerable source;

        private NotifyCollectionChangedEventHandler handlers;

        internal NotifyingCollectionList(IEnumerable source)
        {
            this.source = source;
        }

        /// <summary>Occurs when the collection changes: its own notifications, passed on.</summary>
        /// <remarks>It follows the collection only while it has handlers, so it doesn't outlive its series.</remarks>
        public event NotifyCollectionChangedEventHandler CollectionChanged
        {
            add
            {
                if (this.handlers == null)
                {
                    ((INotifyCollectionChanged)this.source).CollectionChanged += this.OnSourceChanged;
                }

                this.handlers += value;
            }

            remove
            {
                this.handlers -= value;
                if (this.handlers == null)
                {
                    ((INotifyCollectionChanged)this.source).CollectionChanged -= this.OnSourceChanged;
                }
            }
        }

        public int Count => this.source.Cast<object>().Count();

        public bool IsReadOnly => true;

        public bool IsFixedSize => false;

        public bool IsSynchronized => false;

        public object SyncRoot => this;

        public object this[int index]
        {
            get => this.source.Cast<object>().ElementAt(index);
            set => throw new NotSupportedException("The view is read-only.");
        }

        public IEnumerator GetEnumerator() => this.source.GetEnumerator();

        public bool Contains(object value) => this.source.Cast<object>().Contains(value);

        public int IndexOf(object value)
        {
            int index = 0;
            foreach (object item in this.source)
            {
                if (Equals(item, value))
                {
                    return index;
                }

                index++;
            }

            return -1;
        }

        public void CopyTo(Array array, int index)
        {
            foreach (object item in this.source)
            {
                array.SetValue(item, index++);
            }
        }

        public int Add(object value) => throw new NotSupportedException("The view is read-only.");

        public void Clear() => throw new NotSupportedException("The view is read-only.");

        public void Insert(int index, object value) => throw new NotSupportedException("The view is read-only.");

        public void Remove(object value) => throw new NotSupportedException("The view is read-only.");

        public void RemoveAt(int index) => throw new NotSupportedException("The view is read-only.");

        private void OnSourceChanged(object sender, NotifyCollectionChangedEventArgs e) => this.handlers?.Invoke(this, e);
    }
}
