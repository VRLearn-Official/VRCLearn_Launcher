using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace VRCLearn.App.ViewModels;

/// <summary>整批替换时只通知视图一次，避免逐行重新布局。</summary>
internal sealed class ObservableRows<T> : ObservableCollection<T>
{
    public void ReplaceWith(IReadOnlyList<T> rows)
    {
        CheckReentrancy();
        Items.Clear();
        foreach (var row in rows)
        {
            Items.Add(row);
        }

        OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
        OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
        OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
    }
}
