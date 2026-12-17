global using System.Collections.Immutable;
global using System.Composition;

global using Atc.XamlToolkit.SourceGenerators.Analyzers;
global using Atc.XamlToolkit.SourceGenerators.CodeFixers.Refactorings;
global using Atc.XamlToolkit.SourceGenerators.Extensions;
global using Atc.XamlToolkit.SourceGenerators.Extensions.CodeAnalysis;
global using Atc.XamlToolkit.SourceGenerators.Factories;
global using Atc.XamlToolkit.SourceGenerators.Generators.Helpers;
global using Atc.XamlToolkit.SourceGenerators.Inspectors.Helpers;
global using Atc.XamlToolkit.SourceGenerators.Models.AttributeOptions;
global using Atc.XamlToolkit.SourceGenerators.Models.AttributeToGenerate;

global using Microsoft.CodeAnalysis;
global using Microsoft.CodeAnalysis.CodeActions;
global using Microsoft.CodeAnalysis.CodeFixes;
global using Microsoft.CodeAnalysis.CodeRefactorings;
global using Microsoft.CodeAnalysis.CSharp;
global using Microsoft.CodeAnalysis.CSharp.Syntax;
global using Microsoft.CodeAnalysis.FindSymbols;
global using Microsoft.CodeAnalysis.Operations;
global using Microsoft.CodeAnalysis.Text;