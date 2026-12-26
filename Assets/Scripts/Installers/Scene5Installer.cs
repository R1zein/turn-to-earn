using UnityEngine;
using Zenject;

// The main FPS map: player, resource nodes, shop and building, day and night.
//
// Order of bindings is initialization order:
//  1. DayCycle and TimeManager before everyone subscribed to time
//     (DayLighting, WaveService, ClockHudController).
//  2. The session menu opens last and starts the clock on New or Load.
public class Scene5Installer : GameplayInstaller
{
    protected override InputMode BaseInputMode => InputMode.Gameplay;

    protected override void InstallSceneBindings()
    {
        // Single instances already placed in the scene.
        Container.Bind<LevelAnchors>().FromComponentInHierarchy().AsSingle();
        Container.Bind<BaseCore>().FromComponentInHierarchy().AsSingle();
        Container.Bind<Player>().FromComponentInHierarchy().AsSingle();
        Container.Bind<ToolsSwap>().FromComponentInHierarchy().AsSingle();
        Container.Bind<Terrain>().FromComponentInHierarchy().AsSingle();
        Container.Bind<BuildGridOverlay>().FromComponentInHierarchy().AsSingle();

        // Everything born at runtime is born by one of these.
        Container.Bind<EnemySpawner>().AsSingle();
        Container.Bind<BotSpawner>().AsSingle();
        Container.Bind<BuildingPlacer>().AsSingle();
        Container.BindInterfacesAndSelfTo<ResourceNodeSpawner>().AsSingle();

        Container.Bind<Equipment>().AsSingle();
        Container.BindInterfacesAndSelfTo<CraftingService>().AsSingle();
        Container.Bind<ShopService>().AsSingle();
        Container.Bind<BotUpgrades>().AsSingle();
        Container.Bind<StorageService>().AsSingle();
        Container.Bind<BuildGrid>().AsSingle();
        Container.Bind<WallMeshCuts>().AsSingle();
        Container.Bind<WallCorners>().AsSingle();
        Container.Bind<StructureLookup>().AsSingle();
        Container.Bind<WallStairs>().AsSingle();
        Container.Bind<WallRun>().AsSingle();
        Container.Bind<BuildService>().AsSingle();
        Container.Bind<StructureUpgrades>().AsSingle();
        Container.Bind<Dismantler>().AsSingle();
        Container.BindInterfacesTo<PlayerInteraction>().AsSingle();

        Container.Bind<DayCycle>().AsSingle();
        Container.BindInterfacesAndSelfTo<TimeManager>().AsSingle();
        Container.BindInterfacesTo<DayLighting>().AsSingle();
        Container.BindInterfacesAndSelfTo<WaveStragglers>().AsSingle();
        Container.BindInterfacesAndSelfTo<WaveService>().AsSingle();
        Container.BindInterfacesAndSelfTo<CampService>().AsSingle();
        Container.BindInterfacesAndSelfTo<DefeatService>().AsSingle();
        Container.BindInterfacesAndSelfTo<CoreDefense>().AsSingle();

        // UI. StructureWindowController is opened by PlayerInteraction, so it is also bound to itself.
        Container.Bind<ItemCards>().AsSingle();
        Container.Bind<ResourceMarks>().AsSingle();
        Container.BindInterfacesTo<ResourcesHudController>().AsSingle();
        Container.BindInterfacesTo<NoticeHudController>().AsSingle();
        Container.BindInterfacesTo<ClockHudController>().AsSingle();
        Container.BindInterfacesTo<WaveHudController>().AsSingle();
        Container.BindInterfacesTo<CoreHudController>().AsSingle();
        Container.BindInterfacesTo<DefeatPanelController>().AsSingle();
        Container.BindInterfacesTo<PlayerHealthHudController>().AsSingle();
        Container.BindInterfacesTo<ToolBarController>().AsSingle();
        Container.BindInterfacesTo<BuildPanelController>().AsSingle();
        Container.BindInterfacesTo<BuildHintController>().AsSingle();
        Container.BindInterfacesTo<StructurePanelController>().AsSingle();
        Container.BindInterfacesAndSelfTo<StructureWindowController>().AsSingle();
        // Tabs of the structure window, in the order they stand in it.
        Container.BindInterfacesTo<BotsTab>().AsSingle();
        Container.BindInterfacesTo<CraftTab>().AsSingle();
        Container.BindInterfacesTo<StorageTab>().AsSingle();
        Container.BindInterfacesTo<ModifyTab>().AsSingle();

        Container.Bind<SaveFile>().AsSingle();
        Container.Bind<SettlementSave>().AsSingle();
        Container.Bind<GameStarter>().AsSingle();
        Container.BindInterfacesTo<SessionMenuController>().AsSingle();
    }
}
