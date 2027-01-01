public enum LogicEvent
{
    NULL,
    GAME_START,
    TRIGGER_VICTORY,
    TRIGGER_DEFEAT,
    SPAWN_TROOP_REQUEST,
    UPGRADE_TROOP_REQUEST,
    TROOP_PLACED,
    TUTORIAL_TROOP_PLACED,
    RESOURCE_GATHER_1,
    RESOURCE_GATHERED_1,
    RESOURCE_GATHER_2,
    RESOURCE_GATHERED_2,
    TIME_CHANGE,
    TROOP_DESPAWN,
    TROOP_DEATH,
    NOT_ENOUGH_RESOURCES,
    ENOUGH_RESOURCES_UPGRADE,
    NOT_ENOUGH_RESOURCES_UPGRADE,
    TUTORIAL_INCREMENT,
    TUTORIAL_STEP_CHANGED,
    TUTORIAL_FINISHED,
    UI_SOUND,
    SHOP_ITEM_BOUGHT,
    LOW_LIFE_WARNING,
    CAMERA_SHAKE
}

[System.Serializable]
public struct GameEvent<T>
{
    public LogicEvent logicEvent;
    public T data;

    public GameEvent(LogicEvent le, T info)
    {
        logicEvent = le;
        data = info;
    }

    public static implicit operator GameEvent<T>(LogicEvent logicEvent)
    {
        return new GameEvent<T> 
        { 
            logicEvent = logicEvent,
            data = default
        };
    }
}