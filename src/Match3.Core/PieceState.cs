namespace Match3.Core;

// Cracked: survived a match; no match hits it again until it is Idle. Growing: new, in a gap nothing can fall into.
public enum PieceState { Idle, Swapping, Falling, Dying, Shuffling, Cracked, Growing }
