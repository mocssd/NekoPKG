// NekoPKG · Copyright (c) 2026 mocssd · CC BY-NC 4.0 · https://github.com/mocssd/NekoPKG
namespace NekoPKG.Services;

/// <summary>侧边栏猫娘气泡的随机台词池。</summary>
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
        "有喜欢的场景壁纸，记得点“提取图片”哦～",
        "猫耳已经竖起来啦，有新壁纸订阅吗？",
        "要喝杯茶再慢慢挑吗？我陪你一起看，喵～",
        "壁纸提取完成之后，我尾巴会翘起来的！",
        "找不到喜欢的？试试刷新或换个关键词吧，喵～",
        "小声提醒：记得只用于个人备份，不要传播解包内容哦。",
        "今天也在 GitHub 等你来玩，喵～ @mocssd"
    };

    /// <summary>随机抽取一条台词并返回索引，尽量不与上一次重复。</summary>
    public static (string Text, int Index) Pick(int lastIndex)
    {
        int count = Lines.Length;
        if (count == 0) return ("喵～", -1);
        if (count == 1) return (Lines[0], 0);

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
        return (Lines[pick], pick);
    }
}