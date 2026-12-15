using System.Collections.Generic;
using Model.Actions;
using ThePoniesBehaviour.Actions;

namespace ThePoniesBehaviour {

public static class PonyActions {
    public static void RegisterActionProviders() {
        ActionManager.AddObjectActionProviders(new IObjectActionProvider[] {
            new SeatActionProvider(),
            new ToiletActionProvider(),
            new ShowerBathActionProvider(),
            new BedActionProvider(),
            new FoodActionProvider(),
            new PrepareFoodActionProvider(),
            new StereoActionProvider(),
            new Briar.OrchardWork(),
            new Briar.Lessons(),
            new Briar.KitchenGarden(),
            new Briar.AtHome(),
            new Briar.Kitchen(),
            new Briar.ClassicActivities(),
            new Briar.PonyActivities(),
        });
        ActionManager.AddTileActionProviders(new ITileActionProvider[] {
            new MoveActionProvider(),
            new Briar.Market(),
            new Briar.Kitchen()
        });
        ActionManager.AddSocialActionProviders(new ISocialActionProvider[] {
            new WetSelfActionProvider(),
            new Briar.VisitProvider()
        });
    }
}

}