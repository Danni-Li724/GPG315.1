using UnityEditor;
using UnityEngine;

namespace SoloCamera
{
    /// <summary>
    /// menu entries so everything can be made from the Tools menu or the hierarchy's right-click menu, not just the setup window.
    /// they all go through SoloCamSetupService, same as the window.
    /// </summary>
    public static class SoloCamMenu
    {
        const string Root = "GameObject/SoloCam/";

        [MenuItem("Tools/SoloCam/Set Up Main Camera", false, 20)]
        static void ToolsSetUp()
        {
            SoloCamSetupService.SetUpMainCamera();
        }

        [MenuItem("Tools/SoloCam/Create Default Presets", false, 21)]
        static void ToolsPresets()
        {
            SoloCamSetupService.CreateDefaultPresets();
        }

        [MenuItem(Root + "Set Up Main Camera", false, 10)]
        static void SetUp(MenuCommand command)
        {
            if (FirstCall(command))
                SoloCamSetupService.SetUpMainCamera();
        }

        [MenuItem(Root + "State/Follow", false, 11)]
        static void StateFollow(MenuCommand command)
        {
            if (FirstCall(command))
                SoloCamSetupService.CreateState(typeof(FollowBehaviour));
        }

        [MenuItem(Root + "State/Side Scroll", false, 11)]
        static void StateSideScroll(MenuCommand command)
        {
            if (FirstCall(command))
                SoloCamSetupService.CreateState(typeof(SideScrollBehaviour));
        }

        [MenuItem(Root + "State/Top Down", false, 11)]
        static void StateTopDown(MenuCommand command)
        {
            if (FirstCall(command))
                SoloCamSetupService.CreateState(typeof(TopDownBehaviour));
        }

        [MenuItem(Root + "State/Fixed", false, 11)]
        static void StateFixed(MenuCommand command)
        {
            if (FirstCall(command))
                SoloCamSetupService.CreateState(typeof(FixedBehaviour));
        }

        [MenuItem(Root + "Room Group", false, 12)]
        static void RoomGroup(MenuCommand command)
        {
            if (FirstCall(command))
                SoloCamSetupService.CreateRoomGroup();
        }

        [MenuItem(Root + "Bounds", false, 13)]
        static void Bounds(MenuCommand command)
        {
            if (FirstCall(command))
                SoloCamSetupService.CreateBounds();
        }

        [MenuItem(Root + "Zone", false, 14)]
        static void Zone(MenuCommand command)
        {
            if (!FirstCall(command))
                return;

            var selected = Selection.activeGameObject;
            SoloCamSetupService.CreateZone(selected != null ? selected.GetComponent<SoloCamState>() : null);
        }

        // hierarchy menu items run once per selected object, so with three things selected this stops it making three of everything
        static bool FirstCall(MenuCommand command)
        {
            return command.context == null || command.context == Selection.activeObject;
        }
    }
}
