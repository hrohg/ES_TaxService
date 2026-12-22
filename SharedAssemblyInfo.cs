using System.Reflection;

// CashReg, Ecr.Manager և ECR.Services նախագծերի ընդհանուր տվյալները. դրանք տեղադրվում են միասին։
// Տարբերակը՝ major.տարի.ամիսօր.պրոտոկոլ (2.26.1222.1073 = 22.12.2026), օրինակ՝ 5 հունվարի 2027 = 2.27.105.1073։
// Վերջին թվի վերջին երեք նիշը (073) ՀԴՄ պրոտոկոլի տարբերակն է. փոխվում է միայն պրոտոկոլը փոխվելիս։
// AssemblyVersion՝ DLL-ի տարբերակը .NET-ի համար (EcrAdapterBase.Version-ը և EsMarket-ի թարմացման ստուգումը)։
// AssemblyFileVersion՝ ֆայլի տարբերակը Windows-ի համար (ֆայլի Properties → Details)։
// Երկուսը միշտ պետք է համընկնեն. փոխել միասին՝ ամեն թողարկման ժամանակ։
// Պրոտոկոլից առաջ դրված 1-ը պահում է զրոն. առանց դրա .NET-ը 073-ը AssemblyVersion-ում կդարձներ 73։
[assembly: AssemblyCompany("Easy Smart Solutions LTD")]
[assembly: AssemblyCopyright("Copyright © ESS 2014 - 2026")]
[assembly: AssemblyVersion("2.26.1222.1073")]
[assembly: AssemblyFileVersion("2.26.1222.1073")]
