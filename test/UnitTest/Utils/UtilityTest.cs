// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using BootstrapBlazor.Server.Extensions;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using UnitTest.Components;

namespace UnitTest.Utils;

public class UtilityTest : BootstrapBlazorTestBase
{
    [Fact]
    public void GetKeyValue_Ok()
    {
        var foo = new Foo() { Id = 1 };
        var v = Utility.GetKeyValue<Foo, int>(foo);
        Assert.Equal(1, v);
        Assert.Equal(1, Utility.GetKeyValue<Foo, object>(foo));
    }

    [Fact]
    public void GetKeyValue_CustomKeyAttribute()
    {
        var foo = new Cat { Id = 1, Name = "First" };
        Assert.Equal(1, Utility.GetKeyValue<Cat, int>(foo, typeof(CatKeyAttribute)));
        Assert.Equal(1, Utility.GetKeyValue<Cat, object>(foo, typeof(CatKeyAttribute)));
        Assert.Equal("First", Utility.GetKeyValue<Cat, object>(foo, typeof(DescriptionAttribute)));
        Assert.Equal(2, Utility.GetKeyValue<Cat, object>(new Cat { Id = 2 }, typeof(CatKeyAttribute)));
    }

    [Fact]
    public void GetKeyValue_Null()
    {
        Foo? foo = null;
        Assert.Equal(0, Utility.GetKeyValue<object?, int>(foo));
    }

    [Fact]
    public void GetPropertyValue_Ok()
    {
        var model = new Foo() { Name = "Test" };
        var v = Utility.GetPropertyValue(model, nameof(Foo.Name));
        Assert.Equal("Test", v);

        var localizer = Context.Services.GetRequiredService<IStringLocalizer<Foo>>();
        var foo = Foo.Generate(localizer);

        var v1 = Utility.GetPropertyValue<Foo, string>(foo, nameof(Foo.Name));
        Assert.Contains("张三", v1);

        var v2 = Utility.GetPropertyValue<object, object>(foo, nameof(Foo.Name));
        Assert.Contains("张三", v2.ToString());

        var v3 = Utility.GetPropertyValue(foo, nameof(Foo.Name));
        Assert.NotNull(v3);
        Assert.Contains("张三", v3!.ToString());

        IDictionary<string, object?> dynamicModel = new System.Dynamic.ExpandoObject();
        dynamicModel["Name"] = "First";
        Assert.Equal("First", Utility.GetPropertyValue(dynamicModel, "Name"));
        dynamicModel["Name"] = "Second";
        Assert.Equal("Second", Utility.GetPropertyValue(dynamicModel, "Name"));
    }

    [Fact]
    public void GetPropertyValue_DynamicType()
    {
        var type = DynamicObjectHelper.CreateDynamicType("GetPropertyValueTest");
        var first = Activator.CreateInstance(type)!;
        var second = Activator.CreateInstance(type)!;
        var name = type.GetProperty("Name")!;
        name.SetValue(first, "First");

        Assert.Equal("First", Utility.GetPropertyValue(first, "Name"));
        Assert.Null(Utility.GetPropertyValue(second, "Name"));
        name.SetValue(second, "Second");
        Assert.Equal("Second", Utility.GetPropertyValue(second, "Name"));
        Assert.Equal("First", Utility.GetPropertyValue<object, string>(first, "Name"));
        Assert.Equal(((DynamicObject)first).DynamicObjectPrimaryKey, Utility.GetPropertyValue(first, nameof(DynamicObject.DynamicObjectPrimaryKey)));
        Assert.Null(Utility.GetPropertyValue(first, "name"));

        Assert.Null(Utility.GetPropertyValue(first, "Missing"));
        Assert.Throws<InvalidOperationException>(() => Utility.GetPropertyValue<object, string>(first, "Missing"));
        Assert.Throws<InvalidOperationException>(() => Utility.SetPropertyValue(first, "Missing", "Changed"));

        Assert.Null(Utility.GetPropertyValue(first, null!));
        Assert.Throws<ArgumentNullException>(() => Utility.GetPropertyValue<object, string>(first, null!));
        Assert.Throws<ArgumentNullException>(() => Utility.SetPropertyValue(first, null!, "Changed"));
        Assert.Equal("First", Utility.GetPropertyValue(first, "Name"));

        var otherType = DynamicObjectHelper.CreateDynamicType("GetPropertyValueTest");
        var other = Activator.CreateInstance(otherType)!;
        otherType.GetProperty("Name")!.SetValue(other, "Other");
        Assert.Equal("Other", Utility.GetPropertyValue(other, "Name"));

        var module = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("ThrowingGetter"), AssemblyBuilderAccess.RunAndCollect).DefineDynamicModule("Mod");
        var streamType = module.DefineType("DynamicStream", TypeAttributes.Public, typeof(MemoryStream)).CreateType()!;
        var stream = (MemoryStream)Activator.CreateInstance(streamType)!;
        stream.Dispose();
        var exception = Assert.Throws<TargetInvocationException>(() => Utility.GetPropertyValue(stream, nameof(Stream.Length)));
        Assert.IsType<ObjectDisposedException>(exception.InnerException);
    }

    /// <summary>
    /// <para lang="zh">验证动态值类型和特殊属性保留反射读取行为。</para>
    /// <para lang="en">Verifies reflection behavior for emitted value types and special properties.</para>
    /// <para><version>v11.2.5</version></para>
    /// </summary>
    [Fact]
    public void GetPropertyValue_DynamicReflectionFallback()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("SpecialProperties"), AssemblyBuilderAccess.RunAndCollect);
        var module = assembly.DefineDynamicModule("Mod");
        var structBuilder = module.DefineType("Point", TypeAttributes.Public | TypeAttributes.Sealed, typeof(ValueType));
        DefineProperty(structBuilder, "X", typeof(int));
        var point = Activator.CreateInstance(structBuilder.CreateType()!)!;
        point.GetType().GetProperty("X")!.SetValue(point, 42);
        Assert.Equal(42, Utility.GetPropertyValue(point, "X"));

        var builder = module.DefineType("SpecialModel", TypeAttributes.Public, typeof(List<int>));
        var setter = builder.DefineMethod("set_WriteOnly", MethodAttributes.Public, null, [typeof(int)]);
        setter.GetILGenerator().Emit(OpCodes.Ret);
        builder.DefineProperty("WriteOnly", PropertyAttributes.None, typeof(int), null).SetSetMethod(setter);

        var field = builder.DefineField("Number", typeof(int), FieldAttributes.Public);
        var getter = DefineGetter("Reference", typeof(int).MakeByRefType());
        getter.Emit(OpCodes.Ldarg_0);
        getter.Emit(OpCodes.Ldflda, field);
        getter.Emit(OpCodes.Ret);
        DefineDefaultGetter("Span", typeof(Span<int>));
        DefineDefaultGetter("Pointer", typeof(int).MakePointerType());

        var type = builder.CreateType()!;
        var model = Activator.CreateInstance(type)!;
        type.GetField("Number")!.SetValue(model, 7);
        Assert.Equal(7, Utility.GetPropertyValue(model, "Reference"));
        Assert.IsType<Pointer>(Utility.GetPropertyValue(model, "Pointer"));
        Assert.Throws<NotSupportedException>(() => Utility.GetPropertyValue(model, "Span"));
        Assert.Throws<ArgumentException>(() => Utility.GetPropertyValue(model, "WriteOnly"));
        Assert.Throws<TargetParameterCountException>(() => Utility.GetPropertyValue(model, "Item"));

        ILGenerator DefineGetter(string name, Type resultType)
        {
            var method = builder.DefineMethod("get_" + name, MethodAttributes.Public, resultType, null);
            builder.DefineProperty(name, PropertyAttributes.None, resultType, null).SetGetMethod(method);
            return method.GetILGenerator();
        }

        void DefineDefaultGetter(string name, Type resultType)
        {
            var il = DefineGetter(name, resultType);
            il.Emit(OpCodes.Ldloc, il.DeclareLocal(resultType));
            il.Emit(OpCodes.Ret);
        }
    }

    /// <summary>
    /// <para lang="zh">验证动态程序集中的动态对象不会进入共享内存缓存。</para>
    /// <para lang="en">Verifies that emitted dynamic objects bypass the shared memory cache.</para>
    /// <para><version>v11.2.5</version></para>
    /// </summary>
    [Theory]
    [InlineData(AssemblyBuilderAccess.Run)]
    [InlineData(AssemblyBuilderAccess.RunAndCollect)]
    public void GetPropertyValue_EmittedDynamicProvider(AssemblyBuilderAccess access)
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("DynamicProvider"), access);
        var builder = assembly.DefineDynamicModule("Mod").DefineType("Provider", TypeAttributes.Public, typeof(System.Dynamic.DynamicObject));
        DefineProperty(builder, "Name", typeof(string));
        var type = builder.CreateType()!;
        var model = Activator.CreateInstance(type)!;
        type.GetProperty("Name")!.SetValue(model, "Alice");

        var count = Cache.Count;
        Assert.Equal("Alice", Utility.GetPropertyValue<object, string>(model, "Name"));
        Assert.Equal(count, Cache.Count);
    }

    /// <summary>
    /// <para lang="zh">验证未初始化缓存服务时仍可读取动态成员。</para>
    /// <para lang="en">Verifies dynamic member access before the cache service is initialized.</para>
    /// <para><version>v11.2.5</version></para>
    /// </summary>
    [Fact]
    public void GetPropertyValue_WithoutCacheManager()
    {
        // Load a fresh copy instead of resetting the shared CacheManager instance.
        var context = new AssemblyLoadContext(nameof(GetPropertyValue_WithoutCacheManager), isCollectible: true);
        try
        {
            var assembly = context.LoadFromAssemblyPath(typeof(Utility).Assembly.Location);
            var utility = assembly.GetType(typeof(Utility).FullName!, throwOnError: true)!;
            var getValue = utility.GetMethod(nameof(Utility.GetPropertyValue), [typeof(object), typeof(string)])!;
            IDictionary<string, object?> model = new System.Dynamic.ExpandoObject();
            model["Name"] = "Uncached";
            Assert.Equal("Uncached", getValue.Invoke(null, [model, "Name"]));
        }
        finally
        {
            context.Unload();
        }
    }

    [Fact]
    public void GetPropertyValue_DynamicColumns()
    {
        var model = new DynamicColumnsObject();
        model.SetValue("Name", "Value");

        Assert.Equal("Value", Utility.GetPropertyValue<DynamicColumnsObject, string>(model, "Name"));
        Assert.Equal("Value", Utility.GetPropertyValue(model, "Name"));
        Assert.Null(Utility.GetPropertyValue<DynamicColumnsObject, object?>(model, "Missing"));
    }

    [Fact]
    public void GetRange_Ok()
    {
        var attribute = Utility.GetRange<SliderTest.SliderModel>("Value");
        Assert.NotNull(attribute);
    }

    [Fact]
    public void GetSortFunc_Ok()
    {
        var foos = new List<Foo>
        {
            new() { Count = 10 },
            new() { Count = 20 }
        };
        var invoker = Utility.GetSortFunc<Foo>();
        var orderFoos = invoker.Invoke(foos, nameof(Foo.Count), SortOrder.Asc).ToList();
        Assert.True(orderFoos[0].Count < orderFoos[1].Count);
        orderFoos = invoker.Invoke(foos, nameof(Foo.Count), SortOrder.Desc).ToList();
        Assert.True(orderFoos[0].Count > orderFoos[1].Count);
    }

    [Fact]
    public void ElementCount_Ok()
    {
        var p1 = new List<string>() { "1", "2" };
        Assert.Equal(2, LambdaExtensions.ElementCount(p1));

        var p2 = new string[] { "1", "2" };
        Assert.Equal(2, LambdaExtensions.ElementCount(p2));
    }

    [Fact]
    public void GetSortListFunc_Ok()
    {
        var p1 = Utility.GetSortListFunc<Foo>();
        var foos = new Foo[]
        {
            new() { Count = 2, Name = "1" },
            new() { Count = 1, Name = "1" },
            new() { Count = 4, Name = "2" },
            new() { Count = 3, Name = "2" }
        };
        var sortedFoos = p1(foos, ["Name desc", "Count"]);
        Assert.Equal(3, sortedFoos.ElementAt(0).Count);
        Assert.Equal(4, sortedFoos.ElementAt(1).Count);
        Assert.Equal(1, sortedFoos.ElementAt(2).Count);
        Assert.Equal(2, sortedFoos.ElementAt(3).Count);
    }

    [Fact]
    public void GetPlaceHolder_Ok()
    {
        var ph = Utility.GetPlaceHolder<Foo>("Name");
        Assert.Equal("不可为空", ph);

        // 动态类型
        ph = Utility.GetPlaceHolder(DynamicObjectHelper.CreateDynamicType(), "Name");
        Assert.Null(ph);
    }

    [Fact]
    public void Reset_Ok()
    {
        var foo = new Foo()
        {
            Name = "张三"
        };
        Utility.Reset(foo);
        Assert.Null(foo.Name);
    }

    [Fact]
    public void Clone_Ok()
    {
        var dummy = new Dummy()
        {
            Name = "Test"
        };
        var d = Utility.Clone(dummy);
        Assert.NotEqual(d, dummy);
        Assert.Equal(d.Name, dummy.Name);

        // ICloneable
        var o = new MockClone()
        {
            Name = "Test"
        };
        var mo = Utility.Clone(o);
        Assert.NotEqual(o, mo);
        Assert.Equal(o.Name, mo.Name);
    }

    [Fact]
    public void GetNullableBoolItems_Ok()
    {
        var dummy = new Dummy();
        var items = Utility.GetNullableBoolItems(dummy, nameof(Dummy.Complete));
        Assert.Equal("请选择 ...", items[0].Text);
        Assert.Equal("True", items[1].Text);
        Assert.Equal("False", items[2].Text);

        items = Utility.GetNullableBoolItems(typeof(Dummy), nameof(Dummy.Complete));
        Assert.Equal("请选择 ...", items[0].Text);
        Assert.Equal("True", items[1].Text);
        Assert.Equal("False", items[2].Text);

        // 动态类型
        var dynamicType = EmitHelper.CreateTypeByName("test_type", new InternalTableColumn[] { new("Name", typeof(string)) });
        items = Utility.GetNullableBoolItems(dynamicType!, "Name");
        Assert.Equal("请选择 ...", items[0].Text);
        Assert.Equal("True", items[1].Text);
        Assert.Equal("False", items[2].Text);

        // 读取资源文件中的配置值
        var cat = new Cat();
        items = Utility.GetNullableBoolItems(cat, nameof(cat.Name));
        Assert.Equal("test-Name-NullValue", items[0].Text);
        Assert.Equal("True", items[1].Text);
        Assert.Equal("False", items[2].Text);
    }

    [Fact]
    public void GenerateColumns_Ok()
    {
        var cols = Utility.GenerateColumns<Foo>(col => col.GetFieldName() == "Name");
        Assert.Single(cols);
    }

    [Fact]
    public void CreateDisplayByFieldType_Ok()
    {
        var editor = new MockNullDisplayNameColumn("Name", typeof(string));
        var fragment = new RenderFragment(builder => builder.CreateDisplayByFieldType(editor, new Foo() { Name = "Test-Display" }));
        var cut = Context.Render(builder => builder.AddContent(0, fragment));
        Assert.Equal("<div class=\"form-control is-display\">Test-Display</div>", cut.Markup);
    }

    [Fact]
    public void CreateDisplayByFieldType_Parameter()
    {
        var editor = new MockNullDisplayNameColumn("Name", typeof(string))
        {
            ComponentType = typeof(Textarea),
            ComponentParameters = new Dictionary<string, object>()
            {
                { "rows", "3" }
            }
        };
        var fragment = new RenderFragment(builder => builder.CreateDisplayByFieldType(editor, new Foo() { Name = "Test-Display" }));
        var cut = Context.Render(builder => builder.AddContent(0, fragment));
        Assert.Contains("<textarea readonly rows=\"3\"", cut.Markup);
    }

    [Fact]
    public void CreateDisplayByFieldType_FormatString()
    {
        var dt = DateTime.Now;
        var editor = new InternalTableColumn("DateTime", typeof(DateTime?)) { FormatString = "yyyy" };
        var fragment = new RenderFragment(builder => builder.CreateDisplayByFieldType(editor, new Foo() { DateTime = dt }));
        var cut = Context.Render(builder => builder.AddContent(0, fragment));
        Assert.Equal($"<div class=\"form-control is-display\">{dt:yyyy}</div>", cut.Markup);
    }

    [Fact]
    public void CreateDisplayByFieldType_Formatter()
    {
        var dt = DateTime.Now;
        var editor = new InternalTableColumn("DateTime", typeof(DateTime?))
        {
            Formatter = new Func<object?, Task<string?>>(async v =>
            {
                var ret = "";
                await Task.Delay(1);
                if (v is DateTime d)
                {
                    ret = $"{d:yyyyMMddhhmmss}";
                }
                return ret;
            })
        };
        var fragment = new RenderFragment(builder => builder.CreateDisplayByFieldType(editor, new Foo() { DateTime = dt }));
        var cut = Context.Render(builder => builder.AddContent(0, fragment));
        cut.WaitForAssertion(() =>
        {
            Assert.Equal($"<div class=\"form-control is-display\">{dt:yyyyMMddhhmmss}</div>", cut.Markup);
        });
    }

    [Fact]
    public void CreateComponentByFieldType_Ok()
    {
        var editor = new MockNullDisplayNameColumn("Name", typeof(string)) { Readonly = true };
        var fragment = new RenderFragment(builder => builder.CreateComponentByFieldType(new BootstrapBlazorRoot(), editor, new Foo() { Name = "Test-Component" }, skipValidate: true));
        var cut = Context.Render(builder => builder.AddContent(0, fragment));
        Assert.Contains("value=\"Test-Component\"", cut.Markup);
    }

    [Fact]
    public void CreateComponentByFieldType_Customer()
    {
        var editor = new MockNullDisplayNameColumn("TimeSpan", typeof(TimeSpan));
        var fragment = new RenderFragment(builder => builder.CreateComponentByFieldType(new BootstrapBlazorRoot(), editor, new Dummy() { TimeSpan = TimeSpan.FromMinutes(1) }));
        var cut = Context.Render(builder => builder.AddContent(0, fragment));
        Assert.Contains("input type=\"text\"", cut.Markup);
    }

    [Fact]
    public void GetDisplayName_Ok()
    {
        var localizer = Context.Services.GetRequiredService<IStringLocalizer<Foo>>();
        var fooData = new DataTable();
        fooData.Columns.Add(new DataColumn(nameof(Foo.DateTime), typeof(DateTime)) { DefaultValue = DateTime.Now });
        fooData.Columns.Add(nameof(Foo.Name), typeof(string));
        fooData.Columns.Add(nameof(Foo.Complete), typeof(bool));
        fooData.Columns.Add(nameof(Foo.Education), typeof(string));
        fooData.Columns.Add(nameof(Foo.Count), typeof(int));
        Foo.GenerateFoo(localizer, 10).ForEach(f =>
        {
            fooData.Rows.Add(f.DateTime, f.Name, f.Complete, f.Education, f.Count);
        });

        Assert.Equal("日期", localizer[nameof(Foo.DateTime)]);

        var context = new DataTableDynamicContext(fooData, (context, col) =>
        {
            var propertyName = col.GetFieldName();
            if (propertyName == nameof(Foo.DateTime))
            {
                context.AddRequiredAttribute(nameof(Foo.DateTime));
                // 使用 AutoGenerateColumnAttribute 设置显示名称示例
                context.AddAutoGenerateColumnAttribute(nameof(Foo.DateTime), new KeyValuePair<string, object?>[] {
                        new(nameof(AutoGenerateColumnAttribute.Text), localizer[nameof(Foo.DateTime)].Value)
                });
            }
            else if (propertyName == nameof(Foo.Name))
            {
                context.AddRequiredAttribute(nameof(Foo.Name), localizer["Name.Required"].Value);
                // 使用 Text 设置显示名称示例
                col.Text = localizer[nameof(Foo.Name)];
            }
            else if (propertyName == nameof(Foo.Count))
            {
                context.AddRequiredAttribute(nameof(Foo.Count));
                // 使用 DisplayNameAttribute 设置显示名称示例
                context.AddDisplayNameAttribute(nameof(Foo.Count), localizer[nameof(Foo.Count)].Value);
            }
            else if (propertyName == nameof(Foo.Complete))
            {
                col.Filterable = true;
                // 使用 DisplayAttribute 设置显示名称示例
                context.AddDisplayAttribute(nameof(Foo.Complete), new KeyValuePair<string, object?>[] {
                        new(nameof(DisplayAttribute.Name), localizer[nameof(Foo.Complete)].Value)
                });
                context.AddDescriptionAttribute(nameof(Foo.Complete), "Test-Desc");
            }
        });

        // 静态类
        var dn = Utility.GetDisplayName<Foo>(nameof(Foo.Count));
        Assert.Equal("数量", dn);

        // 动态类
        dn = Utility.GetDisplayName(context.GetItems().First(), nameof(Foo.Count));
        Assert.Equal("数量", dn);

        // 静态类
        dn = Utility.GetDisplayName<Foo>(nameof(Foo.Education));
        Assert.Equal("学历", dn);

        // 静态类
        dn = Utility.GetDisplayName(new Foo() { Education = EnumEducation.Middle }, nameof(Foo.Education));
        Assert.Equal("学历", dn);

        // 动态类
        dn = Utility.GetDisplayName(context.GetItems().First(), nameof(Foo.Education));
        Assert.Equal("Education", dn);

        var pi = context.GetItems().First().GetType().GetProperties().FirstOrDefault(i => i.CustomAttributes.Any(a => a.AttributeType == typeof(DescriptionAttribute)));
        var attr = pi!.GetCustomAttribute<DescriptionAttribute>();
        Assert.Equal("Test-Desc", attr!.Description);

        // 动态类未命中字段名
        dn = Utility.GetDisplayName(context.GetItems().First(), "NotExists");
        Assert.Equal("NotExists", dn);

        // 类 Desc
        dn = Utility.GetDisplayName(new Cat(), nameof(Cat.Name));
        Assert.Equal("Cat-Desc", dn);

        // 静态类未命中字段名（不写入缓存）
        dn = Utility.GetDisplayName<Cat>("NotExists");
        Assert.Equal("NotExists", dn);

        dn = Utility.GetDisplayName<TestEnum>(nameof(TestEnum.Name));
        Assert.Equal("Test-Enum-Name", dn);

        dn = Utility.GetDisplayName<TestEnum>(nameof(TestEnum.Address));
        Assert.Equal("Test-Enum-Address", dn);

        // 无显示特性标注的枚举成员 & 未定义枚举值
        dn = Utility.GetDisplayName<TestEnum>(nameof(TestEnum.Plain));
        Assert.Equal(nameof(TestEnum.Plain), dn);

        dn = Utility.GetDisplayName<TestEnum>("NotExists");
        Assert.Equal("NotExists", dn);

        dn = Utility.GetDisplayName<TestEnum?>(nameof(TestEnum.Name));
        Assert.Equal("Test-Enum-Name", dn);
    }

    [Fact]
    public void SetValue_Null()
    {
        var model = new MockDynamicObject();
        var context = new MockDynamicObjectContext();

        // 内部走 null 逻辑
        _ = context.SetValue(model);
    }

    [Fact]
    public void GetJsonStringByTypeName_Ok()
    {
        // improve code coverage
        var option = Context.Services.GetRequiredService<IOptions<JsonLocalizationOptions>>().Value;
        Assert.Empty(Utility.GetJsonStringByTypeName(option, this.GetType().Assembly, "UnitTest.Utils.UtilityTest+Cat1", null, true));

        // dynamic
        var dynamicType = EmitHelper.CreateTypeByName("test_type", new InternalTableColumn[] { new("Name", typeof(string)) });
        Assert.Empty(Utility.GetJsonStringByTypeName(option, dynamicType!.Assembly, "Test"));

        // empty cultureName
        Assert.Empty(Utility.GetJsonStringByTypeName(option, this.GetType().Assembly, "UnitTest.Utils.UtilityTest+Cat1", "", false));
    }

    [Fact]
    public void GetJsonStringByTypeName_UseKeyWhenValueIsNull()
    {
        // improve code coverage
        var option = Context.Services.GetRequiredService<IOptions<JsonLocalizationOptions>>().Value;
        option.UseKeyWhenValueIsNull = true;
        var items = Utility.GetJsonStringByTypeName(option, GetType().Assembly, "UnitTest.Utils.UtilityTest", "en-US", true);

        var test1 = items.FirstOrDefault(i => i.Name == "Test-Null");
        Assert.NotNull(test1);
        Assert.Equal("Test-Null", test1.Value);

        var test2 = items.FirstOrDefault(i => i.Name == "Test-Key");
        Assert.NotNull(test2);
        Assert.Equal("", test2.Value);

        option.UseKeyWhenValueIsNull = false;
        items = Utility.GetJsonStringByTypeName(option, GetType().Assembly, "UnitTest.Utils.UtilityTest", "en-US", true);

        test1 = items.FirstOrDefault(i => i.Name == "Test-Null");
        Assert.NotNull(test1);
        Assert.Equal("", test1.Value);

        test2 = items.FirstOrDefault(i => i.Name == "Test-Key");
        Assert.NotNull(test2);
        Assert.Equal("", test2.Value);
    }

    [Fact]
    public void GetJsonStringByTypeName_CacheAndForceLoad()
    {
        var option = new JsonLocalizationOptions { UseKeyWhenValueIsNull = true };
        var assembly = GetType().Assembly;
        const string typeName = "UnitTest.Utils.UtilityTest";

        var original = Utility.GetJsonStringByTypeName(option, assembly, typeName, "en-US", true)
            .Single(i => i.Name == "Test-Null");
        Assert.Equal("Test-Null", original.Value);

        option.UseKeyWhenValueIsNull = false;
        var cached = Utility.GetJsonStringByTypeName(option, assembly, typeName.ToUpperInvariant(), "en-US")
            .Single(i => i.Name == "Test-Null");
        Assert.Same(original, cached);
        Assert.Empty(Utility.GetJsonStringByTypeName(option, assembly, "Missing.Type", "en-US"));

        var refreshed = Utility.GetJsonStringByTypeName(option, assembly, typeName, "en-US", true)
            .Single(i => i.Name == "Test-Null");
        Assert.Equal("", refreshed.Value);
        Assert.NotSame(original, refreshed);
    }

    [Fact]
    public void GetJsonStringByTypeName_DynamicAssembly()
    {
        var dynamicType = DynamicObjectHelper.CreateDynamicType("GetJsonStringFromAssemblyTest");
        var factory = Context.Services.GetRequiredService<IStringLocalizerFactory>();
        var option = Context.Services.GetRequiredService<IOptions<JsonLocalizationOptions>>().Value;
        option.DisableGetLocalizerFromService = true;
        option.DisableGetLocalizerFromResourceManager = true;

        var localized = factory.Create(dynamicType)["Missing"];
        Assert.True(localized.ResourceNotFound);
        Assert.Equal("Missing", localized.Value);
    }

    private class MockDynamicObject : IDynamicObject
    {
        public Guid DynamicObjectPrimaryKey { get; set; }

        public object? GetValue(string propertyName)
        {
            throw new NotImplementedException();
        }

        public void SetValue(string propertyName, object? value)
        {
            throw new NotImplementedException();
        }
    }

    private class MockDynamicObjectContext : DynamicObjectContext
    {
        public override Task AddAsync(IEnumerable<IDynamicObject> selectedItems)
        {
            throw new NotImplementedException();
        }

        public override Task<bool> DeleteAsync(IEnumerable<IDynamicObject> items)
        {
            throw new NotImplementedException();
        }

        public override IEnumerable<ITableColumn> GetColumns()
        {
            throw new NotImplementedException();
        }

        public override IEnumerable<IDynamicObject> GetItems() => new MockDynamicObject[] { new() { DynamicObjectPrimaryKey = Guid.NewGuid() } };
    }

    [Fact]
    public void GetPropertyValue_Null()
    {
        Foo? foo = null;
        Assert.Throws<ArgumentNullException>(() => Utility.GetPropertyValue<object?, string>(foo, nameof(Foo.Name)));
    }

    [Fact]
    public void SetPropertyValue_Ok()
    {
        var localizer = Context.Services.GetRequiredService<IStringLocalizer<Foo>>();
        var foo = Foo.Generate(localizer);
        var v1 = "张三";
        var val = "李四";
        Utility.SetPropertyValue<Foo, string>(foo, nameof(Foo.Name), val);
        Assert.Equal(foo.Name, val);

        foo.Name = v1;
        Utility.SetPropertyValue<Foo, object>(foo, nameof(Foo.Name), val);
        Assert.Equal(foo.Name, val);

        foo.Name = v1;
        Utility.SetPropertyValue<object, string>(foo, nameof(Foo.Name), val);
        Assert.Equal(foo.Name, val);

        foo.Name = v1;
        Utility.SetPropertyValue<object, object>(foo, nameof(Foo.Name), val);
        Assert.Equal(foo.Name, val);

        var model = new DynamicColumnsObject();
        Utility.SetPropertyValue<object, object>(model, "Name", "Test-Value");
        Assert.Equal("Test-Value", Utility.GetPropertyValue(model, "Name"));
    }

    [Fact]
    public void SetPropertyValue_Null()
    {
        Foo? foo = null;
        Assert.Throws<ArgumentNullException>(() => Utility.SetPropertyValue<object?, object>(foo, nameof(Foo.Name), "1"));
    }

    [Fact]
    public void TryGetProperty_Ok()
    {
        var condition = Utility.TryGetProperty(typeof(Foo), nameof(Foo.Name), out _);
        Assert.True(condition);

        condition = Utility.TryGetProperty(typeof(Foo), "Test1", out _);
        Assert.False(condition);
    }

    private class Dummy : IFormattable
    {
        public string? Name { get; set; }

        public bool? Complete { get; set; }

        public string Field = "";

        public TimeSpan TimeSpan { get; set; }

        public int Id { get; set; }

        public string ToString(string? format, IFormatProvider? formatProvider)
        {
            return Id.ToString(format, formatProvider);
        }
    }

    private class MockClone : ICloneable
    {
        public string? Name { get; set; }

        public object Clone()
        {
            return new MockClone()
            {
                Name = Name
            };
        }
    }

    [Fact]
    public void Copy_Ok()
    {
        var d1 = new Dummy() { Name = "Test" };
        var d2 = new Dummy();
        Utility.Copy(d1, d2);
        Assert.Equal("Test", d2.Name);
    }

    [Fact]
    public void GenerateValueExpression_Exception()
    {
        Assert.Throws<InvalidOperationException>(() => Utility.GenerateValueExpression(new Cat(), "Test", typeof(string)));
        Assert.Throws<InvalidOperationException>(() => Utility.GenerateValueExpression(new Cat(), "Foo.Test", typeof(string)));
    }

    [Fact]
    public void GenerateValueExpression_ComplexPropertyConfiguration()
    {
        var model = new NestedModel { Child = new NestedValue { Name = "Test" } };
        var expression = Assert.IsAssignableFrom<System.Linq.Expressions.LambdaExpression>(
            Utility.GenerateValueExpression(model, "Child.Name", typeof(string), true));

        Assert.Equal("Test", expression.Compile().DynamicInvoke());
        Assert.Throws<InvalidOperationException>(() => Utility.GenerateValueExpression(model, "Child.Name", typeof(string), false));
    }

    [Fact]
    public void ConvertValueToString_Ok()
    {
        var v = new List<int>() { 1, 2, 3 };
        var actual = Utility.ConvertValueToString(v);
        Assert.Equal("1,2,3", actual);

        var val = new double[] { 1.1, 2.0, 3.1 };
        var actual1 = Utility.ConvertValueToString(val);
        Assert.Equal("1.1,2,3.1", actual1);

        var items = new List<SelectedItem>() { new("Test1", "Test1"), new("Test2", "Test2") };
        var actual2 = Utility.ConvertValueToString(items);
        Assert.Equal("Test1,Test2", actual2);

        var objs = new List<object?>() { 1, null, "Test" };
        var actual3 = Utility.ConvertValueToString(objs);
        Assert.Equal("1,,Test", actual3);
    }

    [Fact]
    public void GenerateEditorItems_Ok()
    {
        var cols = Utility.GenerateEditorItems<Foo>();
        Assert.Equal(7, cols.Count());

        cols = Utility.GenerateEditorItems<Foo>(new InternalTableColumn[]
        {
            new("Name", typeof(string)) { Text = "test-Name" }
        });
        Assert.Equal("test-Name", cols.First(i => i.GetFieldName() == "Name").Text);
    }

    [Fact]
    public void GenerateTableColumns_Ok()
    {
        var cols = Utility.GetTableColumns<Cat>(new InternalTableColumn[]
        {
            new(nameof(Cat.Name), typeof(string)) { Text = "test-Name", LookupServiceData = true, IsVisibleWhenAdd = false, IsVisibleWhenEdit = false, IgnoreWhenExport = true }
        });
        Assert.Equal(2, cols.Count());
        Assert.Equal(true, cols.First().LookupServiceData);
        Assert.False(cols.First().IsVisibleWhenAdd);
        Assert.False(cols.First().IsVisibleWhenEdit);
        Assert.True(cols.First().IgnoreWhenExport);
    }

    [Fact]
    public void GetPlaceholder_Ok()
    {
        var text = Utility.GetPlaceHolder<Cat>("Name");
        Assert.Equal("Test-PlaceHolder", text);

        // from resource file
        text = Utility.GetPlaceHolder<Cat>("PlaceHolder");
        Assert.Equal("test-PlaceHolder", text);
    }

    [Fact]
    public void CreateLocalizer_Ok()
    {
        var localizer = Utility.CreateLocalizer<Foo>();
        Assert.NotNull(localizer);
        if (localizer != null)
        {
            Assert.Equal("姓名", localizer["Name"]);
        }

        localizer = Utility.CreateLocalizer<Cat>();
        Assert.NotNull(localizer);
        if (localizer != null)
        {
            Assert.Equal("Name", localizer["Name"]);
            Assert.True(localizer["Name"].ResourceNotFound);
        }

        // dynamic assembly
        var dynamicType = EmitHelper.CreateTypeByName("test_type", new InternalTableColumn[] { new("Name", typeof(string)) });
        localizer = Utility.CreateLocalizer(dynamicType!);
        Assert.Null(localizer);
    }

    [Fact]
    public void GetStringLocalizerFromService_Ok()
    {
        // 动态程序集
        var dynamicType = EmitHelper.CreateTypeByName("test-Type", new InternalTableColumn[] { new("Name", typeof(string)) });
        var localizer = Utility.GetStringLocalizerFromService(dynamicType!.Assembly, dynamicType.Name);
        Assert.Null(localizer);
    }

    [Fact]
    public void GetJsonStringConfig_Ok()
    {
        var option = new JsonLocalizationOptions
        {
            AdditionalJsonFiles = new string[]
            {
                "zh-CN.json"
            }
        };
        var localizedStrings = Utility.GetJsonStringByTypeName(option, this.GetType().Assembly, "BootstrapBlazor.Server.Data.Foo", "zh-CN", true);
        var localizer = localizedStrings.First(i => i.Name == "Name");
        Assert.Equal("Test-Name", localizer.Value);
        Assert.False(localizer.ResourceNotFound);

        // Value is null
        localizer = localizedStrings.First(i => i.Name == "NullName");
        Assert.Equal("", localizer.Value);
        Assert.False(localizer.ResourceNotFound);

        localizer = localizedStrings.First(i => i.Name == "EmptyName");
        Assert.Equal("", localizer.Value);
        Assert.False(localizer.ResourceNotFound);
    }

    [Fact]
    public void IgnoreLocalizerMissing_Ok()
    {
        var option = new JsonLocalizationOptions
        {
            IgnoreLocalizerMissing = true
        };
        Assert.True(option.IgnoreLocalizerMissing);
    }

    [Fact]
    public void GetJsonStringConfig_Fallback()
    {
        // 回落默认语言为 en 测试用例为 zh 找不到资源文件
        var option = new JsonLocalizationOptions();
        var configs = Utility.GetJsonStringByTypeName(option, this.GetType().Assembly, "BootstrapBlazor.Server.Data.Foo", "it-it", true);
        Assert.Empty(configs);
    }

    [Fact]
    public void GetJsonStringConfig_Culture()
    {
        // 回落默认语音为 en 测试用例为 en-US 找不到资源文件
        var option = new JsonLocalizationOptions();
        var configs = Utility.GetJsonStringByTypeName(option, this.GetType().Assembly, "BootstrapBlazor.Server.Data.Foo", "en-US", true);
        Assert.NotEmpty(configs);

        var pi = option.GetType().GetProperty("EnableFallbackCulture", BindingFlags.NonPublic | BindingFlags.Instance);
        pi!.SetValue(option, false);
        configs = Utility.GetJsonStringByTypeName(option, this.GetType().Assembly, "BootstrapBlazor.Server.Data.Foo", "en", true);

        // 禁用回落机制
        // UniTest 未提供 en 资源文件 断言为 Empty
        Assert.Empty(configs);
    }

    [Fact]
    public void Format_Ok()
    {
        var actual = Utility.Format(new Cat() { Name = "test" }, CultureInfo.CurrentCulture);
        Assert.Equal("test", actual);

        Assert.Equal(string.Empty, Utility.Format(null, CultureInfo.CurrentCulture));

        var dt = new DateTime(2026, 12, 30, 1, 2, 3);
        Assert.Equal(dt.ToString(CultureInfo.InvariantCulture.DateTimeFormat), Utility.Format(dt, CultureInfo.InvariantCulture.DateTimeFormat));
        var dto = new DateTimeOffset(dt, TimeSpan.Zero);
        Assert.Equal(dto.ToString(CultureInfo.InvariantCulture.DateTimeFormat), Utility.Format(dto, CultureInfo.InvariantCulture.DateTimeFormat));
        Assert.Equal("abc", Utility.Format("abc", CultureInfo.InvariantCulture));
        Assert.Equal("True", Utility.Format(true, CultureInfo.InvariantCulture));
        Assert.Equal("a", Utility.Format('a', CultureInfo.InvariantCulture));
        Assert.Equal("custom-iv", Utility.Format(new CustomProviderModel(), CultureInfo.InvariantCulture));

        // 实现了 IFormattable 但无公开 ToString(IFormatProvider) 时回退到无参 ToString()
        var dummy = new Dummy() { Id = 1 };
        Assert.Equal(dummy.ToString(), Utility.Format(dummy, CultureInfo.InvariantCulture));
    }

    [Fact]
    public void Format_Format()
    {
        Assert.Equal(string.Empty, Utility.Format(null, "D2"));

        var actual = Utility.Format(1, "D2");
        Assert.Equal("01", actual);

        actual = Utility.Format(new Cat(), "D2");
        Assert.Equal("", actual);

        actual = Utility.Format(new NullToStringModel(), "D2");
        Assert.Equal("", actual);

        actual = Utility.Format(new Dummy() { Id = 1 }, "D2");
        Assert.Equal("01", actual);
    }

    [Fact]
    public void Format_ExplicitIFormattable_FallsBackToToString()
    {
        FormattableString value = $"{1234.5m:N2}";
        var provider = new NumberFormatInfo { NumberDecimalSeparator = "|" };

        Assert.Equal(value.ToString(), Utility.Format(value, "G", provider));
        Assert.Equal(string.Empty, Utility.Format(new ExplicitFormattableNullToStringModel(), "G", provider));
    }

    [Fact]
    public void GetTableColumns_Ok()
    {
        var columns = new InternalTableColumn[]
        {
            new("Name3", typeof(string)),
        };
        var cols = Utility.GetTableColumns<Dog>(columns).ToList();
        Assert.Equal(3, cols.Count);
    }

    [Fact]
    public void GetTableColumnsWithMetadata_Ok()
    {
        TableMetadataTypeService.RegisterMetadataTypes(typeof(Pig).Assembly);
        TableMetadataTypeService.RegisterMetadataType(typeof(PigMetadata), typeof(Pig));
        var cols = Utility.GetTableColumns<Pig>().ToList();
        Assert.Single(cols);
    }

    [Fact]
    public void FormatIp_Test()
    {
        var result = "192.168.1.192".MaskIpString();
        Assert.Equal("192.168.1.###", result);
    }

    /// <summary>
    /// <para lang="zh">验证动态属性和主键缓存不会阻止可回收类型卸载。</para>
    /// <para lang="en">Verifies that property and key caches allow collectible types to unload.</para>
    /// <para><version>v11.2.5</version></para>
    /// </summary>
    [Fact]
    public void DynamicTypeCache_Collectible_Ok()
    {
        var attrAsm = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("CollectibleAttr_" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.RunAndCollect);
        var attrBuilder = attrAsm.DefineDynamicModule("Mod").DefineType("DynamicAttr", TypeAttributes.Public, typeof(Attribute));
        DefineProperty(attrBuilder, nameof(DynamicHolder.Item), typeof(object), typeof(KeyAttribute));
        var attrType = attrBuilder.CreateType()!;
        var (dynamicTypeRef, dynamicAsmRef, missingNameRef, dynamicAttrRef) = ExerciseDynamicTypeCaches(attrType);
        for (var i = 0; i < 15 && (dynamicTypeRef.IsAlive || dynamicAsmRef.IsAlive || missingNameRef.IsAlive || dynamicAttrRef.IsAlive); i++)
        {
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, true, true);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, true, true);
        }

        Assert.False(dynamicTypeRef.IsAlive);
        Assert.False(dynamicAsmRef.IsAlive);
        Assert.False(missingNameRef.IsAlive);
        Assert.False(dynamicAttrRef.IsAlive);
        GC.KeepAlive(attrType);

        [MethodImpl(MethodImplOptions.NoInlining)]
        static (WeakReference TypeRef, WeakReference AsmRef, WeakReference MissingNameRef, WeakReference AttrRef) ExerciseDynamicTypeCaches(Type attrType)
        {
            var asmBuilder = AssemblyBuilder.DefineDynamicAssembly(new AssemblyName("CollectibleUtilityTest_" + Guid.NewGuid().ToString("N")), AssemblyBuilderAccess.RunAndCollect);
            var modBuilder = asmBuilder.DefineDynamicModule("Mod");
            var typeBuilder = modBuilder.DefineType("CollectibleModel", TypeAttributes.Public, typeof(DynamicObject));

            DefineProperty(typeBuilder, "Name", typeof(string), typeof(KeyAttribute));
            DefineProperty(typeBuilder, "Age", typeof(int), typeof(CollectibleKeyAttribute));
            DefineProperty(typeBuilder, nameof(DynamicHolder.Item), typeof(object));
            DefineStaticProperty(typeBuilder, "Tag", typeof(string));

            var dynamicType = typeBuilder.CreateType()!;
            var instance = Activator.CreateInstance(dynamicType)!;
            dynamicType.GetProperty("Name")!.SetValue(instance, "Alice");
            dynamicType.GetProperty("Age")!.SetValue(instance, 42);

            // DynamicPropertyAccessor: instance property (miss + hit), static property fallback, missing & null field
            Assert.Equal("Alice", Utility.GetPropertyValue(instance, "Name"));
            Assert.Equal("Alice", Utility.GetPropertyValue(instance, "Name"));
            Assert.Equal("static-tag", Utility.GetPropertyValue(instance, "Tag"));
            Assert.Null(Utility.GetPropertyValue(instance, "Missing"));
            Assert.Null(Utility.GetPropertyValue(instance, null!));

            // Read and write the emitted properties through their interface and concrete model type.
            var dynObj = (IDynamicObject)instance;
            Assert.Equal("Alice", Utility.GetPropertyValue<IDynamicObject, object?>(dynObj, "Name"));
            Utility.SetPropertyValue<IDynamicObject, object?>(dynObj, "Name", "Bob");
            Assert.Equal("Bob", Utility.GetPropertyValue<IDynamicObject, object?>(dynObj, "Name"));

            var holder = new DynamicHolder { Item = instance };
            var getMi = typeof(Utility).GetMethods()
                .Single(m => m.Name == nameof(Utility.GetPropertyValue) && m.IsGenericMethodDefinition)
                .MakeGenericMethod(typeof(object), dynamicType);
            Assert.Same(instance, getMi.Invoke(null, [holder, nameof(DynamicHolder.Item)]));
            Assert.Same(instance, getMi.Invoke(null, [holder, nameof(DynamicHolder.Item)]));

            var setMi = typeof(Utility).GetMethods()
                .Single(m => m.Name == nameof(Utility.SetPropertyValue) && m.IsGenericMethodDefinition)
                .MakeGenericMethod(typeof(object), dynamicType);
            setMi.Invoke(null, [holder, nameof(DynamicHolder.Item), null]);
            setMi.Invoke(null, [holder, nameof(DynamicHolder.Item), instance]);
            Assert.Same(instance, holder.Item);

            var typedGetter = getMi.GetGenericMethodDefinition().MakeGenericMethod(dynamicType, typeof(string));
            var typedSetter = setMi.GetGenericMethodDefinition().MakeGenericMethod(dynamicType, typeof(string));
            var second = Activator.CreateInstance(dynamicType)!;
            typedSetter.Invoke(null, [second, "Name", "Carol"]);
            Assert.Equal("Carol", typedGetter.Invoke(null, [second, "Name"]));
            Assert.Equal("Bob", typedGetter.Invoke(null, [instance, "Name"]));

            // The runtime type can also be the collectible result type.
            setMi.Invoke(null, [instance, nameof(DynamicHolder.Item), second]);
            Assert.Same(second, getMi.Invoke(null, [instance, nameof(DynamicHolder.Item)]));

            IDictionary<string, object?> expando = new System.Dynamic.ExpandoObject();
            expando["Item"] = instance;
            Assert.Same(instance, getMi.Invoke(null, [expando, "Item"]));

            // KeyValueInvokerCache: default KeyAttribute + static custom attribute on collectible TModel
            var keyMi = typeof(Utility).GetMethod(nameof(Utility.GetKeyValue))!.MakeGenericMethod(dynamicType, typeof(object));
            Assert.Equal("Bob", keyMi.Invoke(null, [instance, null]));
            Assert.Equal("Bob", keyMi.Invoke(null, [instance, typeof(KeyAttribute)]));
            Assert.Equal(42, keyMi.Invoke(null, [instance, typeof(CollectibleKeyAttribute)]));
            Assert.Equal(42, keyMi.Invoke(null, [instance, typeof(CollectibleKeyAttribute)]));

            // The collectible holder and attribute outlive the independently collectible model.
            Assert.Null(keyMi.Invoke(null, [instance, attrType]));
            var dynamicHolder = Activator.CreateInstance(attrType)!;
            setMi.Invoke(null, [dynamicHolder, nameof(DynamicHolder.Item), instance]);
            Assert.Same(instance, getMi.Invoke(null, [dynamicHolder, nameof(DynamicHolder.Item)]));
            var missingName = Guid.NewGuid().ToString();
            Assert.Null(Utility.GetPropertyValue(dynamicHolder, missingName));

            var shortLivedAttr = modBuilder.DefineType("ShortLivedAttr", TypeAttributes.Public, typeof(Attribute)).CreateType()!;
            Assert.Null(Utility.GetKeyValue<Cat, object?>(new Cat { Id = 1 }, shortLivedAttr));
            return (new WeakReference(dynamicType), new WeakReference(dynamicType.Assembly), new WeakReference(missingName), new WeakReference(shortLivedAttr));
        }

        static void DefineStaticProperty(TypeBuilder tb, string name, Type propType)
        {
            var getter = tb.DefineMethod("get_" + name, MethodAttributes.Public | MethodAttributes.Static, propType, null);
            var getIl = getter.GetILGenerator();
            getIl.Emit(OpCodes.Ldstr, "static-tag");
            getIl.Emit(OpCodes.Ret);

            var prop = tb.DefineProperty(name, PropertyAttributes.None, propType, null);
            prop.SetGetMethod(getter);
        }
    }

    private static void DefineProperty(TypeBuilder tb, string name, Type propType, Type? attrType = null)
    {
        var field = tb.DefineField("_" + name, propType, FieldAttributes.Private);
        var getter = tb.DefineMethod("get_" + name, MethodAttributes.Public, propType, null);
        var getIl = getter.GetILGenerator();
        getIl.Emit(OpCodes.Ldarg_0);
        getIl.Emit(OpCodes.Ldfld, field);
        getIl.Emit(OpCodes.Ret);

        var setter = tb.DefineMethod("set_" + name, MethodAttributes.Public, null, [propType]);
        var setIl = setter.GetILGenerator();
        setIl.Emit(OpCodes.Ldarg_0);
        setIl.Emit(OpCodes.Ldarg_1);
        setIl.Emit(OpCodes.Stfld, field);
        setIl.Emit(OpCodes.Ret);

        var prop = tb.DefineProperty(name, PropertyAttributes.None, propType, null);
        prop.SetGetMethod(getter);
        prop.SetSetMethod(setter);
        if (attrType != null)
        {
            prop.SetCustomAttribute(new CustomAttributeBuilder(attrType.GetConstructor(Type.EmptyTypes)!, []));
        }
    }

    private sealed class DynamicHolder
    {
        public object? Item { get; set; }
    }

    /// <summary>
    /// <para lang="zh">标记可回收模型的自定义主键。</para>
    /// <para lang="en">Marks a custom key on a collectible model.</para>
    /// <para><version>v11.2.5</version></para>
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public sealed class CollectibleKeyAttribute : Attribute
    {
    }

    [AutoGenerateClass(Align = Alignment.Center)]
    private class Dog
    {
        public string? Name1 { get; set; }

        [AutoGenerateColumn(Align = Alignment.Center, Order = -2)]
        public string? Name2 { get; set; }
    }

    [TableMetadataFor(typeof(Pig))]
    [AutoGenerateClass(Align = Alignment.Center)]
    private class PigMetadata
    {
        [AutoGenerateColumn(Ignore = true)]
        public string? Name1 { get; set; }

        [AutoGenerateColumn(Align = Alignment.Center, Order = -2)]
        public string? Name2 { get; set; }

        /// <summary>
        /// for test
        /// </summary>
        public static string? StaticProperty1 { get; set; }
    }

    private class Pig
    {
        public string? Name1 { get; set; }

        public string? Name2 { get; set; }
    }

    private class MockNullDisplayNameColumn(string fieldName, Type propertyType) : InternalTableColumn(fieldName, propertyType), IEditorItem
    {
        string IEditorItem.GetDisplayName() => null!;
    }

    private class Cat
    {
        [PlaceHolder("Test-PlaceHolder")]
        [Description("Cat-Desc")]
        public string? Name { get; set; }

        [CatKey]
        public int Id { get; set; }

        public override string ToString() => Name ?? "";
    }

    private class NestedModel
    {
        public NestedValue Child { get; set; } = new();
    }

    private class NestedValue
    {
        public string Name { get; set; } = "";
    }

    private enum TestEnum
    {
        [Description("Test-Enum-Name")]
        Name,

        [Display(Name = "Test-Enum-Address")]
        Address,

        Plain
    }

    [AttributeUsage(AttributeTargets.Property)]
    private class CatKeyAttribute : Attribute
    {

    }

    private class CustomProviderModel
    {
        public string ToString(IFormatProvider? provider) => provider == CultureInfo.InvariantCulture ? "custom-iv" : "custom";
    }

    private class NullToStringModel
    {
        public override string? ToString() => null;
    }

    private class ExplicitFormattableNullToStringModel : IFormattable
    {
        string IFormattable.ToString(string? format, IFormatProvider? formatProvider) => "ignored";

        public override string? ToString() => null;
    }
}
