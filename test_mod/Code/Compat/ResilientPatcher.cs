using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace MCPTest;

/// <summary>
/// 容错的 Harmony 补丁注册器。
///
/// 上游用 <c>_harmony.PatchAll()</c> 一次性注册所有补丁。游戏更新删掉某个 Hook 之后，
/// PatchAll 会直接抛 ArgumentException，导致整个 MCPTest 初始化失败、
/// 桥接端口 21337 起不来——这个 mod 就彻底废了。
///
/// 这里改成逐个补丁注册：
/// 1. 目标方法在当前游戏版本不存在时，先尝试 <see cref="GameCompat.GetAlternateHookNames"/> 里的替代名；
/// 2. 仍然找不到就跳过该补丁并写日志，不影响其它补丁；
/// 3. 注册过程本身出错也只跳过这一个补丁。
/// </summary>
internal static class ResilientPatcher
{
    public static int ApplyAll(Harmony harmony, Action<string> log)
    {
        int applied = 0;
        int skipped = 0;

        Assembly assembly = typeof(ResilientPatcher).Assembly;

        foreach (Type type in assembly.GetTypes())
        {
            PatchTarget? classTarget = DescribeTarget(CustomAttributeData.GetCustomAttributes(type));

            foreach (MethodInfo method in type.GetMethods(
                         BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                IList<CustomAttributeData> methodAttrs = CustomAttributeData.GetCustomAttributes(method);

                bool isPrefix = HasAttribute(methodAttrs, "HarmonyPrefix");
                bool isPostfix = HasAttribute(methodAttrs, "HarmonyPostfix");
                bool isTranspiler = HasAttribute(methodAttrs, "HarmonyTranspiler");
                bool isFinalizer = HasAttribute(methodAttrs, "HarmonyFinalizer");
                if (!isPrefix && !isPostfix && !isTranspiler && !isFinalizer)
                    continue;

                PatchTarget? target = DescribeTarget(methodAttrs) ?? classTarget;
                if (target == null)
                {
                    skipped++;
                    log($"[Patch] 跳过 {type.Name}.{method.Name}: 无法确定补丁目标");
                    continue;
                }

                MethodBase? original = ResolveTarget(target.Type, target.Name);
                if (original == null)
                {
                    skipped++;
                    log($"[Patch] 跳过 {type.Name}.{method.Name}: 当前游戏版本没有 {target.Type.Name}.{target.Name}");
                    continue;
                }

                try
                {
                    harmony.Patch(
                        original,
                        isPrefix ? new HarmonyMethod(method) : null,
                        isPostfix ? new HarmonyMethod(method) : null,
                        isTranspiler ? new HarmonyMethod(method) : null,
                        isFinalizer ? new HarmonyMethod(method) : null);
                    applied++;
                }
                catch (Exception ex)
                {
                    skipped++;
                    log($"[Patch] {type.Name}.{method.Name} 注册失败: {ex.Message}");
                }
            }
        }

        log($"[Patch] 成功注册 {applied} 个补丁，跳过 {skipped} 个。");
        return applied;
    }

    /// <summary>
    /// 从 HarmonyPatch 特性里取出目标类型和方法名。
    /// 用特性构造函数参数而不是 Harmony 内部字段，避免依赖特定 Harmony 版本的实现细节。
    /// </summary>
    private static PatchTarget? DescribeTarget(IList<CustomAttributeData> attributes)
    {
        foreach (CustomAttributeData data in attributes)
        {
            if (data.AttributeType.Name != "HarmonyPatch")
                continue;

            IList<CustomAttributeTypedArgument> args = data.ConstructorArguments;
            for (int i = 0; i + 1 < args.Count; i++)
            {
                // 构造函数参数顺序是 (Type, string)，string 紧跟 Type
                if (args[i].Value is Type targetType
                    && args[i + 1].Value is string methodName
                    && !string.IsNullOrEmpty(methodName))
                {
                    return new PatchTarget(targetType, methodName);
                }
            }
        }

        return null;
    }

    private static bool HasAttribute(IList<CustomAttributeData> attributes, string name)
    {
        foreach (CustomAttributeData data in attributes)
        {
            if (data.AttributeType.Name == name)
                return true;
        }

        return false;
    }

    /// <summary>
    /// 在当前游戏版本里找目标方法；找不到就尝试别名表里的替代名。
    /// </summary>
    private static MethodBase? ResolveTarget(Type targetType, string methodName)
    {
        MethodBase? direct = FindMethod(targetType, methodName);
        if (direct != null)
            return direct;

        foreach (string alternate in GameCompat.GetAlternateHookNames(methodName))
        {
            MethodBase? match = FindMethod(targetType, alternate);
            if (match != null)
                return match;
        }

        return null;
    }

    private static MethodBase? FindMethod(Type type, string name)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic
                                  | BindingFlags.Static | BindingFlags.Instance | BindingFlags.FlattenHierarchy;

        foreach (MethodInfo method in type.GetMethods(flags))
        {
            if (method.Name == name)
                return method;
        }

        return null;
    }

    private sealed class PatchTarget
    {
        public PatchTarget(Type type, string name)
        {
            Type = type;
            Name = name;
        }

        public Type Type { get; }
        public string Name { get; }
    }
}
