using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace GearInventoryPacking.Presentation.Components
{
    public class BulkObservableCollection<T> : ObservableCollection<T>
    {
        public BulkObservableCollection() { }

        public BulkObservableCollection(IEnumerable<T> items) : base(items) { }

        public void ReplaceAll(IEnumerable<T> newItems)
        {
            Items.Clear();
            foreach (var item in newItems)
                Items.Add(item);

            OnCollectionChanged(new NotifyCollectionChangedEventArgs(
                NotifyCollectionChangedAction.Reset));
            OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        }
    }
}