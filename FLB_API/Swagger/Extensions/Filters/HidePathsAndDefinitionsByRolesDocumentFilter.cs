using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Unchase.Swashbuckle.AspNetCore.Extensions.Filters
{
    /// <summary>
    /// Filter for removing Paths and Components from OpenApi documentation without accepted roles.
    /// </summary>
    public class HidePathsAndDefinitionsByRolesDocumentFilter : IDocumentFilter
    {
        #region Fields

        private readonly IEnumerable<string> _acceptedRoles;

        #endregion

        #region Cosntructors

        /// <summary>
        /// Конструктор класса <see cref="HidePathsAndDefinitionsByRolesDocumentFilter"/>.
        /// </summary>
        /// <param name="acceptedRoles"></param>
        public HidePathsAndDefinitionsByRolesDocumentFilter(
            IEnumerable<string> acceptedRoles)
        {
            _acceptedRoles = acceptedRoles;
        }

        #endregion

        #region Methods

        #region GetRequiredDefinitions

        private static List<string> GetRequiredDefinitions(
            IDictionary<string, IOpenApiSchema> schemas,
            JsonSchemaReference reference)
        {
            var result = new List<string?>();

            if (reference?.Id != null)
            {
                if (!result.Contains(reference.Id))
                {
                    result.Add(reference.Id);
                }

                if (schemas.TryGetValue(reference?.Id!, out var responseSchema) && responseSchema != null)
                {
                    if (responseSchema.Properties?.Count > 0)
                    {
                        foreach (var schemaProperty in responseSchema.Properties)
                        {
                            if (schemaProperty.Value is OpenApiSchemaReference schemaPropertyReference && schemaPropertyReference.Reference?.Id != null)
                            {
                                result.Add(schemaPropertyReference.Reference.Id);
                                var responseSchemaPropertySchema = schemas[schemaPropertyReference.Reference.Id];
                                if (responseSchemaPropertySchema is OpenApiSchemaReference responseSchemaPropertySchemaReference && responseSchemaPropertySchemaReference.Reference != null)
                                {
                                    result.AddRange(GetRequiredDefinitions(schemas, responseSchemaPropertySchemaReference.Reference));
                                    if (responseSchemaPropertySchema.Items is OpenApiSchemaReference responseSchemaPropertySchemaItemReference && responseSchemaPropertySchemaItemReference.Reference.Id != null)
                                    {
                                        var itemsSchema = schemas[responseSchemaPropertySchemaItemReference.Reference.Id];
                                        if (itemsSchema is OpenApiSchemaReference itemsSchemaReference && itemsSchemaReference.Reference.Id != null)
                                        {
                                            result.AddRange(GetRequiredDefinitions(schemas, itemsSchemaReference.Reference));
                                        }
                                    }
                                }
                                else if (responseSchemaPropertySchema != null)
                                {
                                    result.AddRange(GetRequiredDefinitions(schemas, schemaPropertyReference.Reference));
                                }
                            }

                            if (schemaProperty.Value?.Items is OpenApiSchemaReference schemaPropertyItemReference && schemaPropertyItemReference.Reference?.Id != null)
                            {
                                result.Add(schemaPropertyItemReference.Reference.Id);
                                var itemsSchema = schemas[schemaPropertyItemReference.Reference.Id];
                                if (itemsSchema is OpenApiSchemaReference itemsSchemaReference && itemsSchemaReference.Reference.Id != null)
                                {
                                    result.AddRange(GetRequiredDefinitions(schemas, itemsSchemaReference.Reference));
                                }

                                if (itemsSchema?.Properties?.Count > 0)
                                {
                                    foreach (var itemsSchemaProperty in itemsSchema.Properties)
                                    {
                                        var itemsSchemaPropertyReference = itemsSchemaProperty.Value as OpenApiSchemaReference;
                                        if (itemsSchemaPropertyReference?.Reference?.Id != null)
                                        {
                                            result.AddRange(GetRequiredDefinitions(schemas, itemsSchemaPropertyReference.Reference));
                                            result.Add(itemsSchemaPropertyReference?.Reference?.Id);
                                        }

                                        var itemsSchemaPropertyReferenceItems = itemsSchemaPropertyReference?.Items as OpenApiSchemaReference;
                                        if (itemsSchemaPropertyReferenceItems?.Reference?.Id != null)
                                        {
                                            result.AddRange(GetRequiredDefinitions(schemas, itemsSchemaPropertyReferenceItems.Reference));
                                        }

                                        if (itemsSchemaProperty.Value?.AllOf?.Count > 0)
                                        {
                                            foreach (var itemsSchemaPropertyAllOf in itemsSchemaProperty.Value.AllOf)
                                            {
                                                var itemsSchemaPropertyAllOfReference = itemsSchemaPropertyAllOf as OpenApiSchemaReference;
                                                if (itemsSchemaPropertyAllOfReference?.Reference?.Id != null)
                                                {
                                                    result.AddRange(GetRequiredDefinitions(schemas, itemsSchemaPropertyAllOfReference.Reference));
                                                }
                                            }
                                        }
                                    }
                                }
                            }

                            if (schemaProperty.Value?.AllOf?.Count > 0)
                            {
                                foreach (var schemaPropertyAllOf in schemaProperty.Value.AllOf)
                                {
                                    var schemaPropertyAllOfReference = schemaPropertyAllOf as OpenApiSchemaReference;
                                    if (schemaPropertyAllOfReference?.Reference?.Id != null)
                                    {
                                        result.AddRange(GetRequiredDefinitions(schemas, schemaPropertyAllOfReference.Reference));
                                    }
                                }
                            }
                        }
                    }

                    var responseSchemaItems = responseSchema?.Items as OpenApiSchemaReference;
                    if (responseSchemaItems?.Reference?.Id != null)
                    {
                        result.Add(responseSchemaItems.Reference.Id);
                        var itemsSchema = schemas[responseSchemaItems.Reference.Id] as OpenApiSchemaReference;
                        if (itemsSchema?.Reference?.Id != null)
                        {
                            result.AddRange(GetRequiredDefinitions(schemas, itemsSchema.Reference));
                        }
                    }
                }
            }

            return result.Distinct().Where(static x => x != null).ToList()!;
        }

        #endregion

        #region RemovePathsAndComponents

        /// <summary>
        /// Remove Paths and Components from OpenApi documentation without accepted roles.
        /// </summary>
        /// <param name="openApiDoc"><see cref="OpenApiDocument"/>.</param>
        /// <param name="paths">Dictionary of openApi paths with <see cref="MethodInfo"/> keys.</param>
        /// <param name="schemas">Dictionary with openApi schemas with scheme name keys.</param>
        /// <param name="acceptedRoles">Collection of accepted roles.</param>
        internal static void RemovePathsAndComponents(
            OpenApiDocument openApiDoc,
            IDictionary<(MethodInfo ActionMethodInfo, Type ControllerType), string> paths,
            IDictionary<string, IOpenApiSchema> schemas,
            IReadOnlyList<string> acceptedRoles)
        {
            var keysForRemove = new List<string>();
            var requiredRefs = new List<string>();

            #region Remove Paths

            foreach (var path in paths)
            {
                var authorizeAttributes = path.Key.ActionMethodInfo.GetCustomAttributes<AuthorizeAttribute>(true);
                foreach (var authorizeAttribute in authorizeAttributes)
                {
                    var authorizeAttributeRoles = authorizeAttribute?.Roles?.Split(',').Select(r => r.Trim()).ToList();
                    var intersect = authorizeAttributeRoles?.Intersect(acceptedRoles);
                    if (intersect == null || !intersect.Any())
                    {
                        keysForRemove.Add($"/{path.Value}");
                    }
                }

                var controllerAuthorizeAttributes = path.Key.ControllerType.GetCustomAttributes<AuthorizeAttribute>(true);
                foreach (var controllerAuthorizeAttribute in controllerAuthorizeAttributes)
                {
                    var authorizeAttributeRoles = controllerAuthorizeAttribute?.Roles?.Split(',').Select(r => r.Trim()).ToList();
                    var intersect = authorizeAttributeRoles?.Intersect(acceptedRoles);
                    if (intersect == null || !intersect.Any())
                    {
                        keysForRemove.Add($"/{path.Value}");
                    }
                }
            }

            foreach (var keyForRemove in keysForRemove)
            {
                openApiDoc.Paths.Remove(keyForRemove);
            }

            #endregion

            #region Remove Components

            foreach (var operation in openApiDoc.Paths?.Where(p => p.Value.Operations != null)?.SelectMany(p => p.Value.Operations!) ?? [])
            {
                if (operation.Value?.Responses != null)
                {
                    foreach (var response in operation.Value.Responses)
                    {
                        var responseValue = response.Value as OpenApiSchemaReference;
                        if (responseValue?.Reference?.Id != null && !requiredRefs.Contains(responseValue.Reference.Id))
                        {
                            requiredRefs.AddRange(GetRequiredDefinitions(schemas, responseValue.Reference));
                            requiredRefs = requiredRefs.Distinct().ToList();
                        }

                        foreach (var responseContentSchema in response.Value?.Content?.Select(rc => rc.Value.Schema) ?? [])
                        {
                            foreach (var responseContentSchemaAllOfItemSchema in responseContentSchema?.AllOf?.OfType<OpenApiSchemaReference>().Where(s => s.Reference.Id != null) ?? [])
                            {
                                if (responseContentSchemaAllOfItemSchema.Reference.Id != null && !requiredRefs.Contains(responseContentSchemaAllOfItemSchema.Reference.Id))
                                {
                                    requiredRefs.AddRange(GetRequiredDefinitions(schemas, responseContentSchemaAllOfItemSchema.Reference));
                                    requiredRefs = requiredRefs.Distinct().ToList();
                                }
                            }

                            var responseContentSchemaRef = response.Value as OpenApiSchemaReference;
                            if (responseContentSchemaRef?.Reference?.Id != null && !requiredRefs.Contains(responseContentSchemaRef.Reference.Id))
                            {
                                requiredRefs.AddRange(GetRequiredDefinitions(schemas, responseContentSchemaRef.Reference));
                                requiredRefs = requiredRefs.Distinct().ToList();
                            }
                        }
                    }
                }

                if (operation.Value?.RequestBody != null)
                {
                    var operationRequestBody = operation.Value?.RequestBody;
                    foreach (var operationRequestBodyContentSchema in operationRequestBody?.Content?.Select(rc => rc.Value.Schema) ?? [])
                    {
                        foreach (var operationRequestBodyContentSchemaAllOfItemSchema in operationRequestBodyContentSchema?.AllOf?.OfType<OpenApiSchemaReference>().Where(s => s.Reference?.Id != null) ?? [])
                        {
                            if (operationRequestBodyContentSchemaAllOfItemSchema?.Reference?.Id != null && !requiredRefs.Contains(operationRequestBodyContentSchemaAllOfItemSchema.Reference.Id))
                            {
                                requiredRefs.AddRange(GetRequiredDefinitions(schemas, operationRequestBodyContentSchemaAllOfItemSchema.Reference));
                                requiredRefs = requiredRefs.Distinct().ToList();
                            }
                        }

                        var operationRequestBodyContentSchemaRef = operationRequestBodyContentSchema as OpenApiSchemaReference;
                        if (operationRequestBodyContentSchemaRef?.Reference?.Id != null && !requiredRefs.Contains(operationRequestBodyContentSchemaRef.Reference.Id))
                        {
                            requiredRefs.AddRange(GetRequiredDefinitions(schemas, operationRequestBodyContentSchemaRef.Reference));
                            requiredRefs = requiredRefs.Distinct().ToList();
                        }
                    }
                }

                foreach (var parameter in openApiDoc.Paths?.Where(p => p.Value.Parameters != null).SelectMany(p => p.Value.Operations?.SelectMany(o => o.Value.Parameters ?? []) ?? []) ?? [])
                {
                    var parameterSchemaRef = parameter.Schema as OpenApiSchemaReference;
                    if (parameterSchemaRef?.Reference?.Id != null && !requiredRefs.Contains(parameterSchemaRef.Reference.Id))
                    {
                        requiredRefs.AddRange(GetRequiredDefinitions(schemas, parameterSchemaRef.Reference));
                        requiredRefs = requiredRefs.Distinct().ToList();
                    }

                    foreach (var parameterContentSchema in parameter?.Content?.Select(rc => rc.Value.Schema) ?? [])
                    {
                        foreach (var parameterContentSchemaAllOfItemSchema in parameterContentSchema?.AllOf?.OfType<OpenApiSchemaReference>().Where(s => s.Reference.Id != null) ?? [])
                        {
                            if (parameterContentSchemaAllOfItemSchema.Reference.Id != null && !requiredRefs.Contains(parameterContentSchemaAllOfItemSchema.Reference.Id))
                            {
                                requiredRefs.AddRange(GetRequiredDefinitions(schemas, parameterContentSchemaAllOfItemSchema.Reference));
                                requiredRefs = requiredRefs.Distinct().ToList();
                            }
                        }

                        var parameterContentSchemaRef = parameterContentSchema as OpenApiSchemaReference;
                        if (parameterContentSchemaRef?.Reference?.Id != null && !requiredRefs.Contains(parameterContentSchemaRef.Reference.Id))
                        {
                            requiredRefs.AddRange(GetRequiredDefinitions(schemas, parameterContentSchemaRef.Reference));
                            requiredRefs = requiredRefs.Distinct().ToList();
                        }
                    }
                }
            }

            var definitionsToDelete = openApiDoc.Components?.Schemas?.Select(d => d.Key).Except(requiredRefs).ToList();
            foreach (var definitionToDelete in definitionsToDelete ?? [])
            {
                openApiDoc.Components!.Schemas!.Remove(definitionToDelete);
            }

            #endregion

            #region Remove Tags

            var tagsDict = new Dictionary<string, int>();
            foreach (var openApiDocTag in openApiDoc.Tags ?? Enumerable.Empty<OpenApiTag>())
            {
                if (!string.IsNullOrEmpty(openApiDocTag.Name))
                {
                    tagsDict.TryAdd(openApiDocTag.Name, 0);
                }
            }

            foreach (var operation in openApiDoc.Paths?.Where(p => p.Value.Operations != null).SelectMany(p => p.Value.Operations!) ?? [])
            {
                if (operation.Value?.Tags?.Count > 0)
                {
                    foreach (var operationTag in operation.Value.Tags)
                    {
                        if (!string.IsNullOrEmpty(operationTag.Name) && tagsDict.TryGetValue(operationTag.Name, out int value))
                        {
                            tagsDict[operationTag.Name] = ++value;
                        }
                    }
                }
            }

            foreach (var tag in tagsDict.Keys)
            {
                if (tagsDict[tag] == 0)
                {
                    var swaggerTag = openApiDoc.Tags?.FirstOrDefault(t => t.Name == tag);
                    if (swaggerTag != null)
                    {
                        openApiDoc.Tags!.Remove(swaggerTag);
                    }
                }
            }

            #endregion
        }

        #endregion

        #region Apply

        /// <summary>
        /// Apply filter.
        /// </summary>
        /// <param name="openApiDoc"><see cref="OpenApiDocument"/>.</param>
        /// <param name="context"><see cref="DocumentFilterContext"/>.</param>
        public void Apply(
            OpenApiDocument openApiDoc,
            DocumentFilterContext context)
        {
            if (!_acceptedRoles.Any())
            {
                return;
            }

            var apiDescriptions = context.ApiDescriptions;
            var schemas = context.SchemaRepository.Schemas;

            var paths = new Dictionary<(MethodInfo, Type), string>();
            foreach (var actionDescriptor in apiDescriptions.Select(ad => ad.ActionDescriptor))
            {
                if (actionDescriptor.AttributeRouteInfo?.Template == null) continue;

                var t = ((ControllerActionDescriptor)actionDescriptor).ControllerTypeInfo.AsType();
                paths.Add((((ControllerActionDescriptor)actionDescriptor).MethodInfo, t), actionDescriptor.AttributeRouteInfo.Template);
            }

            RemovePathsAndComponents(openApiDoc, paths, schemas, _acceptedRoles.ToList());
        }

        #endregion

        #endregion
    }
}