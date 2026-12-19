using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Xml.XPath;

using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using Unchase.Swashbuckle.AspNetCore.Extensions.Extensions;
using Unchase.Swashbuckle.AspNetCore.Extensions.Options;

namespace Unchase.Swashbuckle.AspNetCore.Extensions.Filters
{
    internal class XEnumNamesParameterFilter :
        IParameterFilter
    {
        #region Fields

        private readonly bool _includeXEnumDescriptions;
        private readonly bool _includeXEnumRemarks;
        private readonly string _xEnumNamesAlias;
        private readonly string _xEnumDescriptionsAlias;
        private readonly bool _includeDescriptionFromAttribute;
        private readonly string _newLine;
        private readonly DescriptionSources _descriptionSources;
        private readonly bool _applyFiler;
        private readonly HashSet<XPathNavigator> _xmlNavigators = new HashSet<XPathNavigator>();

        #endregion

        #region Constructors

        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="options"><see cref="FixEnumsOptions"/>.</param>
        /// <param name="configureOptions">An <see cref="Action{FixEnumsOptions}"/> to configure options for filter.</param>
        public XEnumNamesParameterFilter(
            IOptions<FixEnumsOptions> options,
            Action<FixEnumsOptions>? configureOptions = null)
        {
            if (options.Value != null)
            {
                configureOptions?.Invoke(options.Value);

                foreach (var filePath in options.Value.IncludedXmlCommentsPaths ?? [])
                {
                    if (File.Exists(filePath))
                    {
                        _xmlNavigators.Add(new XPathDocument(filePath).CreateNavigator());
                    }
                }
            }

            _includeXEnumDescriptions = options.Value?.IncludeDescriptions ?? false;
            _includeXEnumRemarks = options.Value?.IncludeXEnumRemarks ?? false;
            _descriptionSources = options.Value?.DescriptionSource ?? DescriptionSources.DescriptionAttributes;
            _applyFiler = options.Value?.ApplyParameterFilter ?? false;
            _xEnumNamesAlias = options.Value?.XEnumNamesAlias ?? FixEnumsOptions.DefaultXEnumNamesAlias;
            _xEnumDescriptionsAlias = options.Value?.XEnumDescriptionsAlias ?? FixEnumsOptions.DefaultXEnumDescriptionsAlias;
            _includeDescriptionFromAttribute = options.Value?.IncludeDescriptions ?? false;
            _newLine = options.Value?.NewLine ?? "\n";
        }

        #endregion

        #region Methods

        /// <summary>
        /// Apply the filter.
        /// </summary>
        /// <param name="parameter"><see cref="OpenApiParameter"/>.</param>
        /// <param name="context"><see cref="ParameterFilterContext"/>.</param>
        public void Apply(
            IOpenApiParameter parameter,
            ParameterFilterContext context)
        {
            if (!_applyFiler)
            {
                return;
            }

            var typeInfo = context.ParameterInfo?.ParameterType ?? context.PropertyInfo?.PropertyType;
            if (typeInfo == null)
            {
                return;
            }

            if (parameter is OpenApiParameter apiParameter)
            {
                apiParameter.Extensions ??= new Dictionary<string, IOpenApiExtension>();
            }
            else
            {
                return;
            }

            var enumsArray = new JsonArray();
            var enumsDescriptionsArray = new JsonArray();
            if (typeInfo.IsEnum)
            {
                var names = Enum
                    .GetNames(typeInfo)
                    .Select(name => (Enum.Parse(typeInfo, name), JsonValue.Create(name)))
                    .GroupBy(x => x.Item1)
                    .Select(x => x.LastOrDefault().Item2)
                    .ToList();
                foreach (var name in names)
                {
                    enumsArray.Add(name);
                }

                if (parameter.Extensions?.ContainsKey(_xEnumNamesAlias) is false && enumsArray.Any())
                {
                    parameter.Extensions.Add(_xEnumNamesAlias, new JsonNodeExtension(enumsArray));
                }

                if (_includeXEnumDescriptions)
                {
                    var enumsDescriptions = EnumTypeExtensions
                        .GetEnumValuesDescription(typeInfo, _descriptionSources, _xmlNavigators, _includeXEnumRemarks)
                        .GroupBy(x => x.EnumValue)
                        .Select(x => x.LastOrDefault().EnumDescription);
                    foreach (var enumsDescription in enumsDescriptions)
                    {
                        enumsDescriptionsArray.Add(enumsDescription);
                    }

                    if (parameter.Extensions?.ContainsKey(_xEnumDescriptionsAlias) is false && enumsDescriptionsArray.Any())
                    {
                        parameter.Extensions.Add(_xEnumDescriptionsAlias, new JsonNodeExtension(enumsDescriptionsArray));
                    }
                }
            }
            else if (typeInfo.IsGenericType && parameter.Extensions?.ContainsKey(_xEnumNamesAlias) is false)
            {
                foreach (var genericArgumentType in typeInfo.GetGenericArguments())
                {
                    if (genericArgumentType.IsEnum)
                    {
                        var names = Enum
                            .GetNames(genericArgumentType)
                            .Select(name => (Enum.Parse(genericArgumentType, name), JsonValue.Create(name)))
                            .GroupBy(x => x.Item1)
                            .Select(x => x.LastOrDefault().Item2)
                            .ToList();
                        foreach (var name in names)
                        {
                            enumsArray.Add(name);
                        }

                        if (!parameter.Extensions.ContainsKey(_xEnumNamesAlias) && enumsArray.Any())
                        {
                            parameter.Extensions.Add(_xEnumNamesAlias, new JsonNodeExtension(enumsArray));
                        }

                        if (_includeXEnumDescriptions)
                        {
                            var enumsDescriptions = EnumTypeExtensions
                                .GetEnumValuesDescription(genericArgumentType, _descriptionSources, _xmlNavigators, _includeXEnumRemarks)
                                .GroupBy(x => x.EnumValue)
                                .Select(x => x.LastOrDefault().EnumDescription);
                            foreach (var enumsDescription in enumsDescriptions)
                            {
                                enumsDescriptionsArray.Add(enumsDescription);
                            }

                            if (!parameter.Extensions.ContainsKey(_xEnumDescriptionsAlias) && enumsDescriptionsArray.Any())
                            {
                                parameter.Extensions.Add(_xEnumDescriptionsAlias, new JsonNodeExtension(enumsDescriptionsArray));
                            }
                        }
                    }
                    else if (genericArgumentType.IsArray && genericArgumentType.GetElementType()?.IsEnum == true)
                    {
                        var parameterEnumSchemaReference = parameter.Schema?.Items?.Items as OpenApiSchemaReference;
                        if (parameterEnumSchemaReference?.Reference.Id != null)
                        {
                            var enumSchema = context.SchemaRepository.Schemas[parameterEnumSchemaReference.Reference.Id];
                            var description = enumSchema.AddEnumValuesDescription(_xEnumNamesAlias, _xEnumDescriptionsAlias, _includeDescriptionFromAttribute, _newLine);
                            if (description != null)
                            {
                                if (parameter.Description == null)
                                {
                                    parameter.Description = description;
                                }
                                else if (!parameter.Description.Contains(description))
                                {
                                    parameter.Description += description;
                                }
                            }
                        }
                    }
                }
            }
            else if (typeInfo.IsArray && typeInfo.GetElementType()?.IsEnum == true)
            {
                var parameterEnumSchemaReference = parameter.Schema?.Items as OpenApiSchemaReference;
                var enumSchema = parameterEnumSchemaReference?.Reference.Id != null
                    ? context.SchemaRepository.Schemas[parameterEnumSchemaReference.Reference.Id]
                    : null;
                var description = enumSchema?.AddEnumValuesDescription(_xEnumNamesAlias, _xEnumDescriptionsAlias, _includeDescriptionFromAttribute, _newLine);
                if (description != null)
                {
                    if (parameter.Description == null)
                    {
                        parameter.Description = description;
                    }
                    else if (!parameter.Description.Contains(description))
                    {
                        parameter.Description += description;
                    }
                }
            }
        }

        #endregion
    }
}