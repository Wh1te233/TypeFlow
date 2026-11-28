# TypeFlow 0.4.1

《冰与火之舞》Windows Steam 3.4.0（r150）的英文节奏打字模组。选中官方关卡后，沿用游戏显示的原关卡名、音乐、谱面和时机判定。每次进入关卡或重试，从 50 篇英文短文中随机抽一篇。一篇打完时，若关卡还在继续，就抽取下一篇。短文一轮内不重复。

每拍按屏幕高亮的字符。按对键且通过游戏的时机判定，两颗星球沿谱面前进，文字也前进一位。按错键时当前字符标红，小球停在当前格。词间空格占一拍，轮到空格时在间隙下显示短线。句间直接切换，内置短文没有标点。

短文取材于美国国会图书馆收藏的 1919 年版《伊索寓言》，改写成两句式英文短文。 [《The Aesop for Children》馆藏与使用权说明](https://www.loc.gov/item/19014083/)

## 进入关卡

1. 确保 Unity Mod Manager 中的 **TypeFlow** 已启用。关闭模组菜单，按游戏原来的方式选择官方关卡。
2. 按任意键开始倒数。正式开跑后跟着节拍按高亮字符。英文键位按物理键识别，小写字母直接按对应字母键。

左下角键盘会高亮实际按下的字母键和空格。在 TypeFlow 的选项中可取消勾选 **Show pressed keys**。

打字模式支持单人。长按和自由移动期间沿用游戏自身的操作。自动地砖和中旋不会额外要求一个字符。

在选关界面，也可以从 TypeFlow 的选项打开 60 BPM 的练习关《Keep Time》（**Play TypeFlow practice chart**）。

文字使用关卡标题的原生字体。下一句淡色显示在当前句下方，打完当前句最后一个字母后切换。

## 另行安装

退出游戏。在 Unity Mod Manager 0.33.4 的 **Mods** 页导入 `TypeFlow-0.4.1-UMM.zip`。已有加载器的情况下，也可将 ZIP 里的 `TypeFlow` 文件夹放进游戏的 `Mods` 文件夹。 [Unity Mod Manager 下载](https://www.nexusmods.com/site/mods/21?tab=files)

## 构建

使用 .NET 10 SDK、Steam 3.4.0 r150 安装和 UMM 0.33.4。

```powershell
.\package.ps1 -GameDir 'D:\SteamLibrary\steamapps\common\A Dance of Fire and Ice'
```

脚本先验证短文、洗牌规则和谱面拍数，再将模组、短文库、原创谱面和节拍打包到 `dist`。短文库位于 `Chart/passages.txt`，每行一句，短文之间空一行。可用 Python 和 FFmpeg 运行 `python build-chart.py` 重新生成谱面和节拍。

TypeFlow 在同步和异步输入汇合后的玩家控制流程内，只放行当前字符对应的键，并使用游戏原有的按键时间戳进行判定。原生 `scrPlayer.Hit` 报告成功且移动到下一块地砖后，才增加文字进度。 [官方玩法说明](https://store.steampowered.com/app/977950/_A_Dance_of_Fire_and_Ice/?l=english) · [谱面格式说明](https://learn.modrift.org/libs/level-format)
