using System;
using System.Linq;

using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;
using Unchase.Swashbuckle.AspNetCore.Extensions.Extensions;
using Unchase.Swashbuckle.AspNetCore.Extensions.Options;

namespace Unchase.Swashbuckle.AspNetCore.Extensions.Filters
{
    internal class DisplayEnumsWithValuesDocumentFilter :
        IDocumentFilter
    {
        #region Fields

        private readonly bool _applyFiler;
        private readonly bool _includeDescriptionFromAttribute;
        private readonly string _xEnumNamesAlias;
        private readonly string _xEnumDescriptionsAlias;
        private readonly string _newLine;

        #endregion

        #region Constructors

        /// <summary>
        /// Constructor.
        /// </summary>
        /// <param name="options"><see cref="FixEnumsOptions"/>.</param>
        /// <param name="configureOptions">An <see cref="Action{FixEnumsOptions}"/> to configure options for filter.</param>
        public DisplayEnumsWithValuesDocumentFilter(
            IOptions<FixEnumsOptions> options,
            Action<FixEnumsOptions>? configureOptions = null)
        {
            if (options.Value != null)
            {
                configureOptions?.Invoke(options.Value);
                _includeDescriptionFromAttribute = options.Value.IncludeDescriptions;
                _applyFiler = options.Value.ApplyDocumentFilter;
                _xEnumNamesAlias = options.Value.XEnumNamesAlias;
                _xEnumDescriptionsAlias = options.Value.XEnumDescriptionsAlias;
                _newLine = options.Value.NewLine;
            }

            _xEnumNamesAlias ??= FixEnumsOptions.DefaultXEnumNamesAlias;
            _xEnumDescriptionsAlias ??= FixEnumsOptions.DefaultXEnumDescriptionsAlias;
            _newLine ??= "\n";
        }

        #endregion

        #region Methods

        /// <summary>
        /// Apply the filter.
        /// </summary>
        /// <param name="openApiDoc"><see cref="OpenApiDocument"/>.</param>
        /// <param name="context"><see cref="DocumentFilterContext"/>.</param>
        public void Apply(
            OpenApiDocument openApiDoc,
            DocumentFilterContext context)
        {
            if (!_applyFiler)
            {
                return;
            }

            foreach (var schemaDictionaryItem in openApiDoc.Components?.Schemas?.AsEnumerable() ?? [])
            {
                var schema = schemaDictionaryItem.Value;
                var description = schema.AddEnumValuesDescription(_xEnumNamesAlias, _xEnumDescriptionsAlias, _includeDescriptionFromAttribute, _newLine);
                if (description != null)
                {
                    if (schema.Description == null)
                    {
                        schema.Description = description;
                    }
                    else if (!schema.Description.Contains(description))
                    {
                        schema.Description += description;
                    }
                }
            }

            if (openApiDoc.Paths.Count <= 0)
            {
                return;
            }

            // add enum descriptions to input parameters of every operation
            foreach (var parameter in openApiDoc.Paths.Values
                .Where(v => v.Operations != null)
                .SelectMany(v => v.Operations!)
                .Where(op => op.Value.Parameters != null)
                .SelectMany(op => op.Value.Parameters!))
            {
                IOpenApiSchema? schema = null;
                if ((parameter.Schema as OpenApiSchemaReference)?.Reference == null)
                {
                    if (parameter.Schema?.AllOf?.Count > 0)
                    {
                        schema = context.SchemaRepository.Schemas.FirstOrDefault(s => parameter.Schema.AllOf.OfType<OpenApiSchemaReference>().FirstOrDefault(a => a.Reference.Id == s.Key) != null).Value;
                    }
                    else
                    {
                        continue;
                    }
                }
                else
                {
                    var componentReference = (parameter.Schema as OpenApiSchemaReference)?.Reference.Id;
                    if (!string.IsNullOrWhiteSpace(componentReference))
                    {
                        schema = openApiDoc.Components?.Schemas?[componentReference];
                    }
                }

                if (schema != null)
                {
                    var description = schema.AddEnumValuesDescription(_xEnumNamesAlias, _xEnumDescriptionsAlias, _includeDescriptionFromAttribute, _newLine);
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

            // add enum descriptions to request body
            foreach (var operation in openApiDoc.Paths.Values.Where(v => v.Operations != null).SelectMany(v => v.Operations!))
            {
                var requestBodyContents = operation.Value.RequestBody?.Content;
                if (requestBodyContents != null)
                {
                    foreach (var requestBodyContent in requestBodyContents)
                    {
                        if (requestBodyContent.Value.Schema is OpenApiSchemaReference requestBodyContentSchemaReference && requestBodyContentSchemaReference.Reference.Id != null)
                        {
                            var schema = context.SchemaRepository.Schemas[requestBodyContentSchemaReference.Reference.Id] as OpenApiSchema;
                            if (schema != null)
                            {
                                requestBodyContentSchemaReference.Description = schema.Description;
                                //requestBodyContentSchemaReference.Extensions = schema.Extensions;
                            }
                        }
                    }
                }
            }
        }

        #endregion
    }
}