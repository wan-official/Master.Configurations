using System.ComponentModel;
using Master.Configuration.Abstractions;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.TypeInspectors;

namespace Master.Configuration.Yaml.Serialization;

internal sealed class MasterConfigurationDescriptionTypeInspector : TypeInspectorSkeleton
{
    private readonly ITypeInspector _inner;

    public MasterConfigurationDescriptionTypeInspector(ITypeInspector inner)
    {
        _inner = inner;
    }

    public override IEnumerable<IPropertyDescriptor> GetProperties(Type type, object? container)
    {
        return _inner.GetProperties(type, container)
            .Select(descriptor => new MasterConfigurationDescriptionPropertyDescriptor(descriptor));
    }

    public override string GetEnumName(Type enumType, string name)
    {
        return _inner.GetEnumName(enumType, name);
    }

    public override string GetEnumValue(object enumValue)
    {
        return _inner.GetEnumValue(enumValue);
    }

    public override bool HasParseMethod(Type type)
    {
        return _inner.HasParseMethod(type);
    }

    public override object? Parse(string value, Type type)
    {
        return _inner.Parse(value, type);
    }

    private sealed class MasterConfigurationDescriptionPropertyDescriptor : IPropertyDescriptor
    {
        private readonly IPropertyDescriptor _inner;

        public MasterConfigurationDescriptionPropertyDescriptor(IPropertyDescriptor inner)
        {
            _inner = inner;
        }

        public string Name => _inner.Name;

        public bool AllowNulls => _inner.AllowNulls;

        public bool CanWrite => _inner.CanWrite;

        public Type Type => _inner.Type;

        public Type? TypeOverride
        {
            get => _inner.TypeOverride;
            set => _inner.TypeOverride = value;
        }

        public int Order
        {
            get => _inner.Order;
            set => _inner.Order = value;
        }

        public ScalarStyle ScalarStyle
        {
            get => _inner.ScalarStyle;
            set => _inner.ScalarStyle = value;
        }

        public bool Required => _inner.Required;

        public Type? ConverterType => _inner.ConverterType;

        public T? GetCustomAttribute<T>() where T : Attribute
        {
            if (typeof(T) != typeof(YamlMemberAttribute))
            {
                return _inner.GetCustomAttribute<T>();
            }

            var yamlMember = _inner.GetCustomAttribute<YamlMemberAttribute>();
            if (!string.IsNullOrWhiteSpace(yamlMember?.Description))
            {
                return yamlMember as T;
            }

            var description = GetDescription();
            if (description is null)
            {
                return yamlMember as T;
            }

            yamlMember ??= new YamlMemberAttribute();
            yamlMember.Description = description;
            return yamlMember as T;
        }

        public IObjectDescriptor Read(object target)
        {
            return _inner.Read(target);
        }

        public void Write(object target, object? value)
        {
            _inner.Write(target, value);
        }

        private string? GetDescription()
        {
            var configurationDescription =
                _inner.GetCustomAttribute<MasterConfigurationDescriptionAttribute>()?.Description;
            if (!string.IsNullOrWhiteSpace(configurationDescription))
            {
                return configurationDescription;
            }

            var description = _inner.GetCustomAttribute<DescriptionAttribute>()?.Description;
            return string.IsNullOrWhiteSpace(description) ? null : description;
        }
    }
}
