using System.Numerics;

namespace Match3.Core;

// The animated reshuffle of a board at rest: every piece stands still for the text, then the free ones slide to their new cells.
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

    // False if there is no arrangement with a move: the pieces are idle again where they were.
    public bool Tick(float dt)
    {
        if (!Active) return true;
        _t += dt;
        if (_slides.Count == 0)
        {
            return _t < cfg.ReshuffleTextTime || Rearrange();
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
        return true;
    }

    bool Rearrange()
    {
        var old = board.Pieces(Layer.Main).ToDictionary(p => p.Piece, p => p.At);
        if (!Generator.Rearrange(board, rng, cfg.Colors))
        {
            Active = false;
            foreach (var p in old.Keys) p.State = PieceState.Idle;
            return false;
        }
        foreach (var (cell, p) in board.Pieces(Layer.Main))
        {
            p.Offset = new(old[p].Col - cell.Col, old[p].Row - cell.Row);
            _slides.Add((p, p.Offset));
        }
        _t = 0;
        return true;
    }
}
