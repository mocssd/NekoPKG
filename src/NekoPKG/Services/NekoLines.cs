// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
using System.Globalization;

namespace NekoPKG.Services;

/// <summary>侧边栏猫娘气泡的随机台词池（中英文各 15 条，索引一一对应）。</summary>
public static class NekoLines
{
    public static readonly string[] Lines =
    {
        "喵～都帮你找好啦",
        "今天也要把壁纸抽屉理得整整齐齐，喵！",
        "已经闻到新壁纸的味道啦，快进来看看～",
        "点一张场景壁纸，我帮你把图片拆出来，喵～",
        "悄悄说：搜索框里输入 ID 也能找到壁纸哦～",
        "不管是 pkg 还是 mpkg，丢进来我都能接住！",
        "工作辛苦啦，挑张喜欢的壁纸奖励自己吧，喵～",
        "唔…今天的壁纸库看起来也很热闹呢！",
        "有喜欢的场景壁纸，记得点“加入队列”或“提取图片”哦～",
        "猫耳已经竖起来啦，有新壁纸订阅吗？",
        "要喝杯茶再慢慢挑吗？我陪你一起看，喵～",
        "壁纸提取完成之后，我尾巴会翘起来的！",
        "找不到喜欢的？试试刷新或换个关键词吧，喵～",
        "小声提醒：记得只用于个人备份，不要传播解包内容哦。",
        "今天也在 GitHub 等你来玩，喵～ @mocssd"
    };

    public static readonly string[] EnglishLines =
    {
        "Nya~ I found them all for you!",
        "Let's keep the wallpaper drawer tidy today, nya!",
        "I can smell fresh wallpapers — come take a look~",
        "Pick a scene wallpaper and I'll unpack its images for you, nya~",
        "Psst: you can search by workshop ID too~",
        "pkg or mpkg — toss it in and I'll catch it!",
        "Nice work today. Pick a wallpaper to reward yourself, nya~",
        "Hmm… the library looks lively today!",
        "Found a scene wallpaper you like? Try \"Add to queue\" or \"Extract images\"~",
        "My cat ears are up — any new subscriptions?",
        "Tea first, then browsing? I'll stay with you, nya~",
        "Once extraction finishes, my tail curls up with joy!",
        "Nothing catching your eye? Try refreshing or another keyword, nya~",
        "Gentle reminder: use extracted content for personal backup only and don't redistribute it.",
        "Waiting for you on GitHub today too, nya~ @mocssd"
    };

    public static int Count => Lines.Length;

    public static (string Text, int Index) Pick(int lastIndex, string? language = null)
    {
        bool english = string.Equals(LocalizationService.Normalize(language ?? LocalizationService.CurrentLanguage),
            LocalizationService.English, StringComparison.OrdinalIgnoreCase);
        string[] pool = english ? EnglishLines : Lines;
        int count = pool.Length;
        if (count == 0) return (english ? "Nya~" : "喵～", -1);
        if (count == 1) return (pool[0], 0);

        int pick;
        if (lastIndex < 0 || lastIndex >= count)
        {
            pick = Random.Shared.Next(count);
        }
        else
        {
            pick = Random.Shared.Next(count - 1);
            if (pick >= lastIndex) pick++;
        }
        return (pool[pick], pick);
    }

    /// <summary>按顺序切换到下一条台词（用于点击气泡时逐条切换）。</summary>
    public static (string Text, int Index) Next(int currentIndex, string? language = null)
    {
        bool english = string.Equals(LocalizationService.Normalize(language ?? LocalizationService.CurrentLanguage),
            LocalizationService.English, StringComparison.OrdinalIgnoreCase);
        string[] pool = english ? EnglishLines : Lines;
        int count = pool.Length;
        if (count == 0) return (english ? "Nya~" : "喵～", -1);
        int next = currentIndex < 0 || currentIndex >= count ? 0 : (currentIndex + 1) % count;
        return (pool[next], next);
    }
}