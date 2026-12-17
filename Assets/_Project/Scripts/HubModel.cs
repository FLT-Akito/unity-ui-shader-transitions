using R3;

public class HubModel
{
    readonly ReactiveProperty<int> current = new(0);
    readonly ReactiveProperty<bool> isStopped = new(false);

    public ReadOnlyReactiveProperty<int> Current => current;
    public ReadOnlyReactiveProperty<bool> IsStopped => isStopped;

    public void Select(int index)
    {
        if(isStopped.Value) return;

        current.Value = index;
    }

    public void SetStopped(bool stopped)
    {
        isStopped.Value = stopped;
    }
}
