using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;
using System.Xml.XPath;

using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

using Swashbuckle.AspNetCore.SwaggerGen;

using Unchase.Swashbuckle.AspNetCore.Extensions.Extensions;
using Unchase.Swashbuckle.AspNetCore.Extensions.Options;

namespace Unchase.Swashbuckle.AspNetCore.Extensions.Filters
{
    internal class XEnumNamesSchemaFilter : ISchemaFilter
    {
        #region Fields

        private readonly bool _includeXEnumDescriptions;
        private readonly bool _includeXEnumRemarks;
        private readonly string _xEnumNamesAlias;
        private readonly string _xEnumDescriptionsAlias;
        private readonly string _newLine;
        private readonly DescriptionSources _descriptionSources;
        private readonly bool _applyFiler;
        private readonly HashSet<XPathNavigator> _xmlNavigators = new HashSet<XPathNavigator>();

        #endregion Fields

        #region Constructors

        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="options"><see cref="FixEnumsOptions"/>.</param>
        /// <param name="configureOptions">
        /// An <see cref="Action{FixEnumsOptions}"/> to configure options for filter.
        /// </param>
        public XEnumNamesSchemaFilter(
            IOptions<FixEnumsOptions> options,
            Action<FixEnumsOptions>? configureOptions = null)
        {
            if (options.Value != null)
            {
                configureOptions?.Invoke(options.Value);
                _includeXEnumDescriptions = options.Value.IncludeDescriptions;
                _includeXEnumRemarks = options.Value.IncludeXEnumRemarks;
                _descriptionSources = options.Value.DescriptionSource;
                _applyFiler = options.Value.ApplySchemaFilter;

                foreach (var filePath in options.Value.IncludedXmlCommentsPaths)
                {
                    if (File.Exists(filePath))
                    {
                        _xmlNavigators.Add(new XPathDocument(filePath).CreateNavigator());
                    }
                }
            }

            _xEnumNamesAlias = options.Value?.XEnumNamesAlias ?? FixEnumsOptions.DefaultXEnumNamesAlias;
            _xEnumDescriptionsAlias = options.Value?.XEnumDescriptionsAlias ?? FixEnumsOptions.DefaultXEnumDescriptionsAlias;
            _newLine = options.Value?.NewLine ?? "\n";
        }

        #endregion Constructors

        #region Methods

        /// <summary>
        /// Apply the filter.
        /// </summary>
        /// <param name="schema"><see cref="OpenApiSchema"/>.</param>
        /// <param name="context"><see cref="SchemaFilterContext"/>.</param>
        public void Apply(
            IOpenApiSchema schema,
            SchemaFilterContext context)
        {
            if (!_applyFiler)
            {
                return;
            }

            var typeInfo = context.Type.GetTypeInfo();
            var enumsArray = new JsonArray();
            var enumsDescriptionsArray = new JsonArray();
            if (typeInfo.IsEnum)
            {
                var names = Enum
                    .GetNames(context.Type)
                    .Select(name => (Enum.Parse(context.Type, name), JsonValue.Create(name)))
                    .GroupBy(x => x.Item1)
                    .Select(x => x.LastOrDefault().Item2)
                    .ToList();
                foreach (var name in names)
                {
                    enumsArray.Add(name);
                }

                (schema as OpenApiSchema)?.Extensions ??= new Dictionary<string, IOpenApiExtension>();
                var defaultValue = context.Type.GetCustomAttribute<DefaultValueAttribute>();
                if (defaultValue?.Value != null)
                {
                    var defaultValueName = Enum.GetName(context.Type, defaultValue.Value);
                    if (defaultValueName != null)
                    {
                        schema.Examples?.Add(JsonValue.Create(defaultValueName));
                        if (schema.Extensions?.ContainsKey("example") is false)
                        {
                            schema.Extensions.Add("example", new JsonNodeExtension(JsonValue.Create(defaultValueName)));
                        }
                    }
                }

                if (schema.Extensions?.ContainsKey(_xEnumNamesAlias) is false && enumsArray.Any())
                {
                    schema.Extensions.Add(_xEnumNamesAlias, new JsonNodeExtension(enumsArray));
                }

                if (_includeXEnumDescriptions)
                {
                    var enumsDescriptions = EnumTypeExtensions
                        .GetEnumValuesDescription(context.Type, _descriptionSources, _xmlNavigators, _includeXEnumRemarks)
                        .GroupBy(x => x.EnumValue)
                        .Select(x => x.LastOrDefault().EnumDescription);
                    foreach (var enumDescription in enumsDescriptions)
                    {
                        enumsDescriptionsArray.Add(enumDescription);
                    }

                    if (schema.Extensions?.ContainsKey(_xEnumDescriptionsAlias) is false && enumsDescriptionsArray.Any())
                    {
                        schema.Extensions.Add(_xEnumDescriptionsAlias, new JsonNodeExtension(enumsDescriptionsArray));
                    }
                }

                return;
            }

            // add "x-enumNames" or its alias for schema with generic types
            (schema as OpenApiSchema)?.Extensions ??= new Dictionary<string, IOpenApiExtension>();
            if (typeInfo.IsGenericType && schema.Extensions?.ContainsKey(_xEnumNamesAlias) is false)
            {
                foreach (var genericArgumentType in typeInfo.GetGenericArguments())
                {
                    if (genericArgumentType.IsEnum)
                    {
                        if (schema.Properties?.Count > 0)
                        {
                            foreach (var schemaProperty in schema.Properties)
                            {
                                var schemaPropertyValue = schemaProperty.Value;
                                var propertySchema = context.SchemaRepository.Schemas.FirstOrDefault(s => schemaPropertyValue.AllOf?.OfType<OpenApiSchemaReference>().FirstOrDefault(a => a.Reference.Id == s.Key) != null).Value;
                                if (propertySchema != null)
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

                                    var defaultValue = genericArgumentType.GetCustomAttribute<DefaultValueAttribute>();
                                    if (defaultValue?.Value != null)
                                    {
                                        (schemaPropertyValue as OpenApiSchema)?.Extensions ??= new Dictionary<string, IOpenApiExtension>();
                                        var defaultValueName = Enum.GetName(genericArgumentType, defaultValue.Value);
                                        if (defaultValueName != null)
                                        {
                                            schemaPropertyValue.Examples?.Add(JsonValue.Create(defaultValueName));
                                            if (schemaPropertyValue.Extensions?.ContainsKey("example") is false)
                                            {
                                                schemaPropertyValue.Extensions.Add("example", new JsonNodeExtension(JsonValue.Create(defaultValueName)));
                                            }
                                        }
                                    }

                                    if (enumsArray.Any())
                                    {
                                        (schemaPropertyValue as OpenApiSchema)?.Extensions ??= new Dictionary<string, IOpenApiExtension>();
                                        schemaPropertyValue.Extensions?.TryAdd(_xEnumNamesAlias, new JsonNodeExtension(enumsArray));
                                    }

                                    if (_includeXEnumDescriptions)
                                    {
                                        var enumsDescriptions = EnumTypeExtensions
                                            .GetEnumValuesDescription(genericArgumentType, _descriptionSources, _xmlNavigators, _includeXEnumRemarks)
                                            .GroupBy(x => x.EnumValue)
                                            .Select(x => x.LastOrDefault().EnumDescription);
                                        foreach (var enumDescription in enumsDescriptions)
                                        {
                                            enumsDescriptionsArray.Add(enumDescription);
                                        }

                                        if (enumsDescriptionsArray.Any())
                                        {
                                            (schemaPropertyValue as OpenApiSchema)?.Extensions ??= new Dictionary<string, IOpenApiExtension>();
                                            schemaPropertyValue.Extensions?.TryAdd(_xEnumDescriptionsAlias, new JsonNodeExtension(enumsDescriptionsArray));
                                        }
                                    }

                                    var description = propertySchema.AddEnumValuesDescription(_xEnumNamesAlias, _xEnumDescriptionsAlias, _includeXEnumDescriptions, _newLine);
                                    if (description != null)
                                    {
                                        if (schemaPropertyValue.Description == null)
                                        {
                                            schemaPropertyValue.Description = description;
                                        }
                                        else if (!schemaPropertyValue.Description.Contains(description))
                                        {
                                            schemaPropertyValue.Description += description;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }

            if (schema.Properties?.Count > 0)
            {
                foreach (var schemaProperty in schema.Properties)
                {
                    var schemaPropertyValue = schemaProperty.Value;
                    var propertySchema = context.SchemaRepository.Schemas.FirstOrDefault(s => schemaPropertyValue.AllOf?.OfType<OpenApiSchemaReference>().FirstOrDefault(a => a.Reference.Id == s.Key) != null).Value;
                    var description = propertySchema?.AddEnumValuesDescription(_xEnumNamesAlias, _xEnumDescriptionsAlias, _includeXEnumDescriptions, _newLine);
                    if (description != null)
                    {
                        if (schemaPropertyValue.Description == null)
                        {
                            schemaPropertyValue.Description = description;
                        }
                        else if (!schemaPropertyValue.Description.Contains(description))
                        {
                            schemaPropertyValue.Description += description;
                        }
                    }
                }
            }
        }

        #endregion Methods
    }
}