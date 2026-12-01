using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace QuietGrove.Analyzers
{
    /// <summary>
    /// 컴포넌트(<c>~Component</c>) struct에 메서드, 생성자, 프로퍼티, 인덱서, 연산자, 이벤트 같은 함수가 없는지 검사한다.
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class ComponentFunctionAnalyzer : DiagnosticAnalyzer
    {
        private static readonly DiagnosticDescriptor _rule = new DiagnosticDescriptor(
            DIAGNOSTIC_IDENTIFIER,
            "컴포넌트에는 함수를 두지 않는다",
            "{0}",
            "Design",
            DiagnosticSeverity.Warning,
            isEnabledByDefault: true);

        public const string DIAGNOSTIC_IDENTIFIER = "QG0027";

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(_rule);

        /// <summary>
        /// 분석 동작을 등록한다.
        /// </summary>
        /// <param name="context">Roslyn이 넘기는 분석 등록 문맥</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(OnCompilationStart);
        }

        private static void OnCompilationStart(CompilationStartAnalysisContext context)
        {
            if (!AnalyzerScopeUtility.IsProjectAssembly(context.Compilation))
            {
                return;
            }

            context.RegisterSymbolAction(AnalyzeType, SymbolKind.NamedType);
        }

        private static void AnalyzeType(SymbolAnalysisContext context)
        {
            INamedTypeSymbol type = (INamedTypeSymbol)context.Symbol;
            if (type.TypeKind != TypeKind.Struct || !AnalyzerScopeUtility.HasDataSuffix(type.Name))
            {
                return;
            }

            foreach (ISymbol member in type.GetMembers())
            {
                if (member.IsImplicitlyDeclared || !IsFunction(member))
                {
                    continue;
                }

                string message = $"'{type.Name}'은(는) 컴포넌트라 함수 '{member.Name}'을(를) 두지 않는다. 동작은 System에 둔다.";
                context.ReportDiagnostic(Diagnostic.Create(_rule, member.Locations[0], message));
            }
        }

        private static bool IsFunction(ISymbol member)
        {
            if (member is IPropertySymbol || member is IEventSymbol)
            {
                return true;
            }

            if (!(member is IMethodSymbol method))
            {
                return false;
            }

            // 프로퍼티·이벤트의 접근자는 그 프로퍼티·이벤트에서 한 번만 알린다
            return method.AssociatedSymbol == null;
        }
    }
}
