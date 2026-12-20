namespace Match3.Game;

// A number that runs up to its target in Layout.CountTime.
public class CountUp
{
    private int _from, _target;
    private float _age = Layout.CountTime;
    private float Rest => 1 - _age / Layout.CountTime; // 1 = just started, 0 = there
    public int Value => _target - (int)((_target - _from) * Rest * Rest);
    public float Scale => 1 + Layout.CountPop * Rest * Rest;

    public void Step(int target, float dt)
    {
        if (target != _target) (_from, _target, _age) = (Value, target, 0);
        _age = Math.Min(Layout.CountTime, _age + dt);
    }
}
