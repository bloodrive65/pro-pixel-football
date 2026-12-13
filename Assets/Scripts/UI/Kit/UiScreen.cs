namespace ProPixelFootball
{
    /// <summary>
    /// One screen (or pop-up) of the pixel UI. The host calls Tick then Draw every frame.
    /// Keep Tick and Draw free of Unity engine calls so screens can be rendered outside Unity for checking;
    /// anything that needs the engine goes behind "if (Host != null)".
    /// </summary>
    public abstract class UiScreen
    {
        /// <summary>The host showing this screen. Null when a screen is rendered outside Unity.</summary>
        public UiHost Host;

        /// <summary>False = the screens below (or the game field) stay visible underneath.</summary>
        public virtual bool Opaque => true;

        public virtual void OnEnter() { }
        public virtual void OnExit() { }

        /// <summary>Input and animation. Called once per frame, only for the top screen.</summary>
        public abstract void Tick(MenuInput input, float dt);

        /// <summary>Redraw everything. Called every frame.</summary>
        public abstract void Draw(PixelUI ui);
    }
}
