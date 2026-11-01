public enum ConversationState
{
    SmallTalk,
    Transition,
    Business
}

public sealed class ConversationStateMachine
{
    // Hysteresis to avoid oscillations
    private double _score;                   // running score
    private readonly double _upThresh;       // enter Business when _score ≥ _upThresh
    private readonly double _downThresh;     // enter SmallTalk when _score ≤ _downThresh
    private readonly double _decay;          // decay per tick to forget old signals

    public ConversationState State { get; private set; } = ConversationState.SmallTalk;

    public ConversationStateMachine(double upThresh = 2.0, double downThresh = -2.0, double decay = 0.15)
    {
        _upThresh = upThresh;
        _downThresh = downThresh;
        _decay = decay;
    }

    public void TickDecay() => _score *= (1.0 - _decay);

    // Positive signals push toward Business; negative toward SmallTalk
    public void AddSignal(double delta)
    {
        _score += delta;

        if (_score >= _upThresh && State != ConversationState.Business)
            State = ConversationState.Business;
        else if (_score <= _downThresh && State != ConversationState.SmallTalk)
            State = ConversationState.SmallTalk;
        else if (_score < _upThresh && _score > _downThresh)
            State = ConversationState.Transition;
    }
}
