// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.ComponentModel;
using System.Globalization;

namespace UnitTest.Extensions;

public class EnumExtensionsTest : BootstrapBlazorTestBase
{
    [Fact]
    public void ToDisplayName_Ok()
    {
        var dn = EnumEducation.Middle.ToDisplayName();
        Assert.Equal("中学", dn);
    }

    [Fact]
    public void ToDescriptionString()
    {
        Type? type = null;
        var actual = type.ToDescriptionString(nameof(SortOrder.Desc));
        Assert.Equal("", actual);

        type = typeof(EnumEducation);
        actual = type.ToDescriptionString(null);
        Assert.Equal("", actual);

        actual = type.ToDescriptionString("");
        Assert.Equal("", actual);

        actual = type.ToDescriptionString("Test");
        Assert.Equal("Test", actual);
    }

    [Fact]
    public void ToDescriptionString_EnumFields()
    {
        var type = typeof(DescriptionTestEnum);

        Assert.Equal("Described value", DescriptionTestEnum.Described.ToDescriptionString());
        Assert.Equal("Described value", type.ToDescriptionString(nameof(DescriptionTestEnum.Described)));
        Assert.Equal(nameof(DescriptionTestEnum.Plain), DescriptionTestEnum.Plain.ToDescriptionString());
        Assert.Equal(nameof(DescriptionTestEnum.Plain), type.ToDescriptionString(nameof(DescriptionTestEnum.Plain)));
        Assert.Equal("Described value", typeof(DescriptionTestEnum?).ToDescriptionString(nameof(DescriptionTestEnum.Described)));
        Assert.Equal("42", ((DescriptionTestEnum)42).ToDescriptionString());
    }

    [Fact]
    public void ToDescriptionString_NonEnumFields()
    {
        var type = typeof(DescriptionTestFields);

        Assert.Equal("Described field", type.ToDescriptionString(nameof(DescriptionTestFields.Described)));
        Assert.Equal(nameof(DescriptionTestFields.Plain), type.ToDescriptionString(nameof(DescriptionTestFields.Plain)));
        Assert.Equal("Missing", type.ToDescriptionString("Missing"));
    }

    [Fact]
    public void ToDescriptionString_DerivedAttributeReflectsCultureChanges()
    {
        var originalCulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
            Assert.Equal("en-US", DescriptionTestEnum.Localized.ToDescriptionString());

            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");
            Assert.Equal("zh-CN", DescriptionTestEnum.Localized.ToDescriptionString());
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
        }
    }

    [Fact]
    public void ToSelectList_Ok()
    {
        var type = typeof(EnumEducation);
        var ret = type.ToSelectList();

        Assert.Equal(2, ret.Count);
        Assert.Equal("小学", ret[0].Text);
        Assert.Equal("中学", ret[1].Text);

        ret = type.ToSelectList(new SelectedItem("", "全部"));
        Assert.Equal(3, ret.Count);
        Assert.Equal("小学", ret[1].Text);
        Assert.Equal("中学", ret[2].Text);
    }

    private enum DescriptionTestEnum
    {
        [Description("Described value")]
        Described,
        Plain,
        [CultureDescription]
        Localized
    }

    private sealed class DescriptionTestFields
    {
        [Description("Described field")]
        public const string Described = "";
        public const string Plain = "";
    }

    private sealed class CultureDescriptionAttribute : DescriptionAttribute
    {
        public override string Description => CultureInfo.CurrentUICulture.Name;
    }
}
