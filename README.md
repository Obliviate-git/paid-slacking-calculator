# 带薪摸鱼计算器

运行在Windows上的桌面工资计算器，支持右下角小窗、大窗和系统托盘后台运行。

按月薪、本月工作日和每日7小时计算收入，仅在08:30—11:30、13:30—17:30累积。金额每秒刷新，保留3位小数。大窗提供今日和本月税前、税后收入，支持北京五险一金、企业年金、累计预扣个税、年度奖金、发薪倒计时、工作记录、敲木鱼以及便签和节日彩蛋。

## 编译与运行

在Windows10或Windows11的PowerShell中进入源码目录，使用系统的.NET Framework编译器运行以下命令。

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:带薪摸鱼计算器.exe /win32icon:fish.ico /reference:System.Xml.Linq.dll Calculator.cs Dashboard.cs Earnings.cs ActivityStore.cs ActivityViews.cs BonusWindow.cs FestivalNotes.cs
```

双击生成的`带薪摸鱼计算器.exe`即可运行。关闭窗口后程序留在系统托盘，再次运行程序会打开已有实例。

## 数据保存

薪资设置保存在当前Windows用户目录下的`.paid-slacking-calculator/settings.xml`中。工作记录、年度奖金和敲木鱼次数保存在同一目录的`activity.sqlite3`中。仓库的忽略规则覆盖这些数据文件。

## 日历与字体

已内置2026年中国大陆节假日与调休安排，其他年份按周一至周五计算工作日。农历节日使用.NET农历日历识别，清明日期表覆盖2000—2100年。

界面使用方正黑体、Noto Sans SC、Noto Serif SC和Segoe UI系列字体，缺少字体时由Windows回退到可用字体。
