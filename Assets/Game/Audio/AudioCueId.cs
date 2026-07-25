namespace Game.Audio
{
    /// <summary>
    /// 与音频交付表中的 27 个音效 ID 一一对应。
    /// 后续玩法模块只依赖该枚举，不直接依赖具体 AudioClip。
    /// </summary>
    public enum AudioCueId
    {
        Ambience,
        ClockTick,
        UrgentClockTick,
        TimerZero,
        CameraShutter,
        PhotoSuccess,
        PhotoMiss,
        TimeoutMiss,
        BestMoment,
        NextRound,
        ButtonClick,
        ButtonHover,
        TitleMusic,
        OrangeCatEntrance,
        OrangeCatFootstep,
        OrangeCatMeow,
        ShadowOmen,
        BlackCatDash,
        BlackCatFootstep,
        BlackCatExit,
        FinaleCatEntrance,
        FinaleOmen,
        FinaleHighlight,
        FinaleCatExit,
        AlbumOpen,
        AlbumPhotoReveal,
        AlbumMusic
    }

    public enum AudioCueCategory
    {
        SoundEffect,
        Music,
        Ambience
    }
}
