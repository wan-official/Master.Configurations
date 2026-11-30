using System.Collections;
using System.ComponentModel;
using System.Reflection;
using System.Xml.Linq;
using System.Xml.Serialization;
using Master.Configuration.Abstractions;

namespace Master.Configuration.Xml.Serialization;

internal sealed class XmlDescriptionCommentEmitter
{
    private readonly HashSet<(XElement Element, string Comment)> _addedComments = [];
    private readonly HashSet<(XElement Element, Type Type)> _visitedElements = [];

    public void AddComments(XDocument document, Type type)
    {
        var root = document.Root
            ?? throw new InvalidOperationException("序列化后的 XML 文档缺少根元素。");

        AddElementComments(root, type);
    }

    private void AddElementComments(XElement element, Type type)
    {
        type = UnwrapNullable(type);
        if (!_visitedElements.Add((element, type)))
        {
            return;
        }

        AddDescriptionBefore(element, GetDescription(type));
        if (IsSimpleType(type) || IsCollection(type))
        {
            return;
        }

        foreach (var member in GetSerializableMembers(type))
        {
            if (member.IsDefined(typeof(XmlIgnoreAttribute), inherit: true))
            {
                continue;
            }

            var description = GetDescription(member);
            var memberType = GetMemberType(member);
            var xmlAttribute = member.GetCustomAttribute<XmlAttributeAttribute>(inherit: true);
            var xmlText = member.GetCustomAttribute<XmlTextAttribute>(inherit: true);
            var xmlAnyAttribute =
                member.GetCustomAttribute<XmlAnyAttributeAttribute>(inherit: true);

            if (xmlAttribute is not null || xmlText is not null || xmlAnyAttribute is not null)
            {
                AddDescriptionBefore(element, description);
                continue;
            }

            if (member.IsDefined(typeof(XmlAnyElementAttribute), inherit: true))
            {
                continue;
            }

            var xmlArray = member.GetCustomAttribute<XmlArrayAttribute>(inherit: true);
            if (xmlArray is not null)
            {
                AddArrayComments(element, member, memberType, xmlArray, description);
                continue;
            }

            var xmlElements = member
                .GetCustomAttributes<XmlElementAttribute>(inherit: true)
                .ToArray();
            if (xmlElements.Length > 0)
            {
                AddElementMemberComments(
                    element,
                    member.Name,
                    memberType,
                    xmlElements,
                    description);
                continue;
            }

            var targets = FindDirectChildren(
                element,
                elementName: null,
                fallbackName: member.Name);
            if (targets.Count == 0)
            {
                continue;
            }

            AddDescriptionBefore(targets[0], description);
            if (IsCollection(memberType))
            {
                AddCollectionItemComments(
                    targets[0],
                    member,
                    GetCollectionItemType(memberType));
            }
            else
            {
                AddElementComments(targets[0], memberType);
            }
        }
    }

    private void AddElementMemberComments(
        XElement element,
        string memberName,
        Type memberType,
        XmlElementAttribute[] xmlElements,
        string? description)
    {
        var targets = new List<(XElement Element, Type Type)>();
        foreach (var xmlElement in xmlElements)
        {
            var elementName = xmlElement.ElementName;
            if (string.IsNullOrWhiteSpace(elementName))
            {
                elementName = memberName;
            }

            var nestedType = xmlElement.Type
                ?? (IsCollection(memberType)
                    ? GetCollectionItemType(memberType)
                    : memberType);

            foreach (var target in FindDirectChildren(
                         element,
                         elementName,
                         namespaceName: xmlElement.Namespace))
            {
                targets.Add((target, nestedType));
            }
        }

        if (targets.Count == 0)
        {
            return;
        }

        AddDescriptionBefore(targets[0].Element, description);
        foreach (var (target, nestedType) in targets)
        {
            AddElementComments(target, nestedType);
        }
    }

    private void AddArrayComments(
        XElement element,
        MemberInfo member,
        Type memberType,
        XmlArrayAttribute xmlArray,
        string? description)
    {
        var targets = FindDirectChildren(
            element,
            xmlArray.ElementName,
            member.Name,
            xmlArray.Namespace);
        if (targets.Count == 0)
        {
            return;
        }

        var container = targets[0];
        AddDescriptionBefore(container, description);
        AddCollectionItemComments(container, member, GetCollectionItemType(memberType));
    }

    private void AddCollectionItemComments(
        XElement container,
        MemberInfo member,
        Type itemType)
    {
        var xmlItems = member
            .GetCustomAttributes<XmlArrayItemAttribute>(inherit: true)
            .ToArray();
        if (xmlItems.Length == 0)
        {
            foreach (var item in container.Elements())
            {
                AddElementComments(item, itemType);
            }

            return;
        }

        if (xmlItems.Length == 1
            && string.IsNullOrWhiteSpace(xmlItems[0].ElementName))
        {
            var nestedType = xmlItems[0].Type ?? itemType;
            foreach (var item in container.Elements())
            {
                AddElementComments(item, nestedType);
            }

            return;
        }

        foreach (var xmlItem in xmlItems)
        {
            var itemName = xmlItem.ElementName;
            if (string.IsNullOrWhiteSpace(itemName))
            {
                itemName = GetMemberName(xmlItem.Type ?? itemType);
            }

            var nestedType = xmlItem.Type ?? itemType;
            foreach (var item in FindDirectChildren(
                         container,
                         itemName,
                         namespaceName: xmlItem.Namespace))
            {
                AddElementComments(item, nestedType);
            }
        }
    }

    private void AddDescriptionBefore(XElement element, string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return;
        }

        if (_addedComments.Add((element, description)))
        {
            element.AddBeforeSelf(new XComment(NormalizeComment(description)));
        }
    }

    private static string NormalizeComment(string description)
    {
        var normalized = description.ReplaceLineEndings("\n");
        if (normalized.Contains("--", StringComparison.Ordinal)
            || normalized.EndsWith("-", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "XML 注释不能包含连续的 '-'，且不能以 '-' 结尾。");
        }

        return $" {normalized} ";
    }

    private static List<XElement> FindDirectChildren(
        XElement element,
        string? elementName,
        string? fallbackName = null,
        string? namespaceName = null)
    {
        var name = !string.IsNullOrWhiteSpace(elementName)
            ? elementName
            : fallbackName;
        return string.IsNullOrWhiteSpace(name)
            ? []
            : element.Elements()
                .Where(child =>
                    child.Name.LocalName == name
                    && (string.IsNullOrEmpty(namespaceName)
                        || child.Name.NamespaceName == namespaceName))
                .ToList();
    }

    private static IEnumerable<MemberInfo> GetSerializableMembers(Type type)
    {
        foreach (var property in type.GetProperties(
                     BindingFlags.Instance | BindingFlags.Public))
        {
            if (property.CanRead && property.GetIndexParameters().Length == 0)
            {
                yield return property;
            }
        }

        foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public))
        {
            if (!field.IsStatic && !field.IsLiteral)
            {
                yield return field;
            }
        }
    }

    private static string? GetDescription(MemberInfo member)
    {
        var configurationDescription = member
            .GetCustomAttribute<MasterConfigurationDescriptionAttribute>(inherit: true)
            ?.Description;
        if (!string.IsNullOrWhiteSpace(configurationDescription))
        {
            return configurationDescription;
        }

        var description = member
            .GetCustomAttribute<DescriptionAttribute>(inherit: true)
            ?.Description;
        return string.IsNullOrWhiteSpace(description) ? null : description;
    }

    private static Type GetMemberType(MemberInfo member)
    {
        return member switch
        {
            PropertyInfo property => property.PropertyType,
            FieldInfo field => field.FieldType,
            _ => throw new ArgumentOutOfRangeException(nameof(member))
        };
    }

    private static Type GetCollectionItemType(Type type)
    {
        type = UnwrapNullable(type);
        if (type.IsArray)
        {
            return type.GetElementType() ?? typeof(object);
        }

        var enumerableType = type.GetInterfaces()
            .Append(type)
            .FirstOrDefault(candidate =>
                candidate.IsGenericType
                && candidate.GetGenericTypeDefinition() == typeof(IEnumerable<>));
        return enumerableType?.GetGenericArguments()[0] ?? typeof(object);
    }

    private static string GetMemberName(Type type)
    {
        var elementName = type.GetCustomAttribute<XmlRootAttribute>(inherit: false)
            ?.ElementName;
        if (!string.IsNullOrWhiteSpace(elementName))
        {
            return elementName;
        }

        var typeName = type.GetCustomAttribute<XmlTypeAttribute>(inherit: false)
            ?.TypeName;
        return string.IsNullOrWhiteSpace(typeName) ? type.Name : typeName;
    }

    private static Type UnwrapNullable(Type type)
    {
        return Nullable.GetUnderlyingType(type) ?? type;
    }

    private static bool IsCollection(Type type)
    {
        return type != typeof(string)
            && type != typeof(byte[])
            && typeof(IEnumerable).IsAssignableFrom(type);
    }

    private static bool IsSimpleType(Type type)
    {
        type = UnwrapNullable(type);
        return type.IsPrimitive
            || type.IsEnum
            || type == typeof(string)
            || type == typeof(decimal)
            || type == typeof(DateTime)
            || type == typeof(DateTimeOffset)
            || type == typeof(TimeSpan)
            || type == typeof(Guid)
            || type == typeof(Uri)
            || type == typeof(object);
    }
}
