namespace Wentylacja.Core.Model;

public enum DuctShape
{
    Rectangular,
    Round,
    RectRound
}

public enum DuctElementKind
{
    Run,
    Elbow,
    Tee,
    Reducer,
    Cap,
    Plenum,
    Flexible,
    Transition,
    Grille,
    Damper,
    FireDamper,
    Silencer,
    Fan,
    Filter,
    Coil,
    FlexConnector,
    Custom
}

public enum ProjectionView
{
    Plan,
    Side,
    Section
}

public enum SystemKind
{
    Nawiew,
    Wywiew,
    Wyciag,
    Inne
}

public enum DrawingUnit
{
    Millimeter,
    Centimeter,
    Meter
}

public enum ReducerShape
{
    RectRect,
    RoundRound,
    RectRound
}
