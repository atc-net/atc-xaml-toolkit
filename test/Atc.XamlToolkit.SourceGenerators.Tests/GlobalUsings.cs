global using System.Collections.Immutable;
global using System.Diagnostics.CodeAnalysis;
global using System.Reflection;
global using System.Text.RegularExpressions;

global using Atc.XamlToolkit.SourceGenerators.Analyzers;
global using Atc.XamlToolkit.SourceGenerators.Builders;
global using Atc.XamlToolkit.SourceGenerators.CodeFixers.CodeFixes;
global using Atc.XamlToolkit.SourceGenerators.CodeFixers.Refactorings;
global using Atc.XamlToolkit.SourceGenerators.Collections;
global using Atc.XamlToolkit.SourceGenerators.Extensions;
global using Atc.XamlToolkit.SourceGenerators.Factories;
global using Atc.XamlToolkit.SourceGenerators.Generators;
global using Atc.XamlToolkit.SourceGenerators.Generators.Helpers;
global using Atc.XamlToolkit.SourceGenerators.Inspectors;
global using Atc.XamlToolkit.SourceGenerators.Models;
global using Atc.XamlToolkit.SourceGenerators.Models.AttributeToGenerate;
global using Atc.XamlToolkit.SourceGenerators.Models.ToGenerate;
global using Atc.XamlToolkit.SourceGenerators.Tests.XUnitTestBase;
global using Atc.XUnit;

global using Microsoft.CodeAnalysis;
global using Microsoft.CodeAnalysis.CodeActions;
global using Microsoft.CodeAnalysis.CodeFixes;
global using Microsoft.CodeAnalysis.CodeRefactorings;
global using Microsoft.CodeAnalysis.CSharp;
global using Microsoft.CodeAnalysis.Diagnostics;
global using Microsoft.CodeAnalysis.Text;