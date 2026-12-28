// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Prefabs;
using CMiX.Core.Texturing.Filters;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Drop;
using CMiX.Studio.Avalonia.Tree.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Composition = CMiX.Core.Compositing.Composition;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Tree.Drop;

// The reasons of a refused drop in the two languages. The names of the items stay as the project has them.
public class TreeDropTextTests
{
    // The scenes S1 and S2 of the group A share the entity E. The group B has one scene.
    private static Scene CreateNamedScene()
    {
        var scene = CreateScene();
        scene.LayerOfA(0).ModelEntityManager.AddItem(typeof(Entity));
        var entity = (IPrefab)scene.LayerOfA(0).ModelEntityManager.ManagerData.Items[0];
        scene.LayerOfA(1).ModelEntityManager.AddExistingItem(entity);
        entity.Name.Value = "E";
        scene.A.Name.Value = "A";
        scene.B.Name.Value = "B";
        scene.LayerOfA(0).Name.Value = "S1";
        scene.LayerOfA(1).Name.Value = "S2";
        return scene;
    }

    private static IControl Created(Type type) => (IControl)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(type);

    [AvaloniaTheory]
    [InlineData(typeof(Blur), typeof(Entity), "Cannot put Filter in Entity", "无法将滤镜放入实体")]
    [InlineData(typeof(Layer), typeof(Composition), "Cannot put Scene in Group", "无法将场景放入编组")]
    [InlineData(typeof(ZoomModifier), typeof(Layer), "Cannot put Zoom modifier in Scene", "无法将变焦修改器放入场景")]
    public void CannotHold_AnItemAndAnOwner_NamesTheirKinds(Type itemType, Type ownerType, string english, string chinese)
    {
        var item = Created(itemType);

        Assert.Equal(english, TreeDropText.CannotHold(item, ownerType));
        LanguageScope.RunInChinese(() => Assert.Equal(chinese, TreeDropText.CannotHold(item, ownerType)));
    }

    [AvaloniaFact]
    public void CannotTake_InChinese_NamesTheOwnerFirst()
    {
        var scene = CreateNamedScene();

        LanguageScope.RunInChinese(() =>
            Assert.Equal("\"A\"不能接收\"B\"", TreeDropText.CannotTake(scene.LayerNodeOfA(0).List!, scene.NodeB)));
    }

    [AvaloniaFact]
    public void AlsoHeldBy_TwoScenes_NamesTheTwo()
    {
        var scene = CreateNamedScene();
        Layer[] sharing = [scene.LayerOfA(0), scene.LayerOfA(1)];

        Assert.Equal("Scenes \"S1\" and \"S2\" also hold it", TreeDropText.AlsoHeldBy(sharing));
        LanguageScope.RunInChinese(() => Assert.Equal("场景\"S1\"和\"S2\"也包含它", TreeDropText.AlsoHeldBy(sharing)));
    }

    [AvaloniaFact]
    public void DescribeBlock_ASceneOrAnEntityInChinese_PutsEachNameAtItsPlace()
    {
        var scene = CreateNamedScene();
        var source = scene.LayerNodeOfA(0);
        var entity = source.Rows<EntitiesGroup>()[0];

        LanguageScope.RunInChinese(() =>
        {
            var ofScene = TreeDropText.DescribeBlock(source, scene.NodeB, DropPosition.Inside, [(IPrefab)entity.Item!]);
            var ofEntity = TreeDropText.DescribeBlock(entity, scene.NodeB, DropPosition.Inside, [scene.LayerOfA(1)]);

            Assert.StartsWith("无法将\"S1\"移到\"B\"。\n此场景与\"A\"的其他场景共用条目：E。\n", ofScene.ReplaceLineEndings("\n"));
            Assert.StartsWith("无法将\"E\"移到\"B\"。\n\"A\"的其他场景也使用此条目：\"S2\"。\n", ofEntity.ReplaceLineEndings("\n"));
        });
    }

    [AvaloniaFact]
    public void DescribeRefusal_ADropAtTheRootInChinese_NamesTheRoot()
    {
        var scene = CreateNamedScene();

        LanguageScope.RunInChinese(() =>
        {
            var reason = TreeDropText.AlreadyIn(scene.LayerNodeOfA(0), scene.A);
            var text = TreeDropText.DescribeRefusal(scene.LayerNodeOfA(0), scene.NodeB, DropPosition.After, reason);

            Assert.Equal("无法将\"S1\"移到根级。\n\"S1\"已在\"A\"中。", text.ReplaceLineEndings("\n"));
        });
    }
}
