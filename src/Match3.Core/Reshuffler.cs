using System.Numerics;

namespace Match3.Core;

// The animated reshuffle of a board at rest: every piece stands still for the text, then slides to its new cell.
class Reshuffler(Board board, Random rng, GameConfig cfg)
{
    readonly List<(Piece Piece, Vector2 From)> _slides = []; // offsets at the start of the slide; empty while standing still
    float _t;
    public bool Active { get; private set; }

    public void Start()
    {
        Active = true;
        _t = 0;
        foreach (var cell in board.Cells) board[cell]!.State = PieceState.Shuffling;
    }

    public void Tick(float dt)
    {
        if (!Active) return;
        _t += dt;
        if (_slides.Count == 0)
        {
            if (_t >= cfg.ReshuffleTextTime) Rearrange();
            return;
        }

        float k = _t < cfg.ReshuffleSlideTime ? 1 - _t / cfg.ReshuffleSlideTime : 0;
        Active = k > 0;
        foreach (var (p, from) in _slides)
        {
            p.Offset = from * k;
            p.Progress = Active ? 1 - k : 0;
            if (!Active) p.State = PieceState.Idle;
        }
        if (!Active) _slides.Clear();
    }

    void Rearrange()
    {
        var old = board.Cells.ToDictionary(cell => board[cell]!);
        Generator.Rearrange(board, rng, cfg.Colors);
        foreach (var cell in board.Cells)
        {
            var p = board[cell]!;
            p.Offset = new(old[p].Col - cell.Col, old[p].Row - cell.Row);
            _slides.Add((p, p.Offset));
        }
        _t = 0;
    }
}
