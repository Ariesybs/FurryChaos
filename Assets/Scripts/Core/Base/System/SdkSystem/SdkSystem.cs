public class SdkSystem : LogicSystem
{
    public SteamSdk SteamSdk;

    public override void OnInit()
    {
        SteamSdk = new SteamSdk(this);
        SubSystems.Add(SteamSdk);
        base.OnInit();
    }
}