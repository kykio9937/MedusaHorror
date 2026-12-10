"""生成中文HTML学习手册与源码索引；仅导出指定文件，不扫描私人目录。"""
from pathlib import Path
import argparse, datetime, hashlib, html, json, re, shutil, subprocess
from markdown_it import MarkdownIt

parser=argparse.ArgumentParser()
parser.add_argument('--output',required=True)
args=parser.parse_args()
root=Path(__file__).resolve().parents[1]
out=Path(args.output).resolve();out.mkdir(parents=True,exist_ok=True)
(out/'验收证据').mkdir(exist_ok=True)
work=root.parent/'PlayerAnimationWork'/'ContentDelivery'
def git(*args):
    return subprocess.check_output(['git','-c',f'safe.directory={root.as_posix()}',*args],cwd=root).decode('utf-8','replace')

body=(root/'docs/学习手册正文.md').read_text(encoding='utf-8-sig')
body+='\n\n'+(root/'docs/学习手册近期补充.md').read_text(encoding='utf-8-sig')
body+='\n\n'+(root/'docs/面试Demo补齐清单.md').read_text(encoding='utf-8-sig')
paths=sorted((root/'Assets/Scripts').rglob('*.cs'))+sorted((root/'Assets/Editor').glob('*.cs'))
lines=['# 附录A：项目源码索引','', '以下是当前磁盘源码的自动索引，不表示每个脚本均已绑定到场景或全面测试。核心说明优先看正文；编辑器工具只用于开发。','', '| 文件 | 声明/用途线索 | 行数 |','| --- | --- | --- |']
total=0
for p in paths:
    s=p.read_text(encoding='utf-8-sig',errors='replace'); count=len(s.splitlines());total+=count
    declarations=re.findall(r'\b(?:class|interface|enum|struct)\s+(\w+)',s)
    summary=re.search(r'<summary>(.*?)</summary>',s,re.S)
    desc=re.sub(r'\s*///\s*',' ',summary.group(1)).strip() if summary else ', '.join(dict.fromkeys(declarations))
    desc=re.sub(r'\s+',' ',desc).replace('|','/')[:155]
    rel=p.relative_to(root).as_posix()
    lines.append(f'| `{rel}` | {desc} | {count} |')
lines+=['',f'索引范围：Assets/Scripts与Assets/Editor，共{len(paths)}个C#文件、约{total}行（含注释与空行）。不将第三方包或行数当作个人手写工作量。','',
 '# 附录B：Git开发时间线','', '下面直接读取仓库提交历史。标题描述的是当时改动，不保证所有旧功能仍是当前规则。','', '| 提交 | 日期 | 当时提交标题 |','| --- | --- | --- |']
for row in git('log','--reverse','--date=short','--format=%h\t%ad\t%s').splitlines():
    h,d,title=row.split('\t',2);lines.append(f'| {h} | {d} | {title.replace("|","/")} |')
fingerprint=json.loads((work/'original-player-fingerprint.json').read_text(encoding='utf-8'))
lines+=['','# 附录C：本次资源更新真实验收','', 'V1、V2、服务不可用与损坏包用例使用同一个原始客户端，V2只重建Addressables内容。指纹同时包含业务程序集，避免只比较Unity启动程序造成证据不足。','', '```json',json.dumps(fingerprint,ensure_ascii=False,indent=2),'```','', '重试用例使用单独RetryPlayer：修正测试前提，已缓存V2时不再要求一定有目录变化；这不是重新证明旧客户端更新，而是独立验证恢复后的资源可用。','']
for name in ['player-build.txt','retry-player-build.txt','v1-build.txt','v2-build.txt','probe-v1.txt','probe-v2.txt','probe-offline.txt','probe-corrupt.txt','probe-retry.txt','hospital-integration.txt']:
    p=work/name
    if p.exists():
        lines+=['### '+name,'','```text',p.read_text(encoding='utf-8-sig',errors='replace').strip(),'```','']
        (out/'验收证据').mkdir(exist_ok=True);shutil.copy2(p,out/'验收证据'/name)
lines+=['','异常用例主动模拟断网/错误资源，因此相应Player日志出现资源加载错误是预期现象，不能把这些故障注入日志与正常构建错误混为一谈。应用层租约/句柄归零也不等于引擎所有内存分配归零。','',
 '# 附录D：复现实验操作','',
 '1. 在Unity菜单执行“Medusa → 资源更新 → 配置并构建V1”，备份对应content_state。此命令会重置演示内容到V1，不要用于覆盖正在发布的真实版本。',
 '2. 调用ContentDeliveryBuild.BuildDemoPlayer构建一次实验客户端。',
 '3. 在项目根目录执行 `python tools/serve_content_demo.py --version v1`，仅在本机提供资源。',
 '4. 启动实验客户端或在W1靠近补给终端按E，选择“检查更新 / 重试”。',
 '5. 执行“构建V2差异更新”，把实验工作目录active-version.txt改为v2；再次使用原客户端检查更新。',
 '6. 改为offline模拟不可用，改为corrupt模拟损坏；查看错误状态和本地回退，恢复v2后重试。',
 '7. 不再需要服务器时，在运行服务器的终端按Ctrl+C。服务器不应开机自启，不对公网暴露。','',
 '完整命令与代码可从项目tools和Assets/Editor读取；当前演示默认输出目录在E:/UnityProjects/PlayerAnimationWork/ContentDelivery，换电脑需修改配置。','',
 '# 附录E：官方学习资料','',
 '- [Unity 2022.3 手册](https://docs.unity3d.com/2022.3/Documentation/Manual/index.html)',
 '- [Addressables 1.21 手册](https://docs.unity3d.com/Packages/com.unity.addressables@1.21/manual/index.html)',
 '- [资源更新工作流](https://docs.unity3d.com/Packages/com.unity.addressables@1.21/manual/ContentUpdateWorkflow.html)',
 '- [Addressables 内存管理](https://docs.unity3d.com/Packages/com.unity.addressables@1.21/manual/MemoryManagement.html)',
 '- [Unity Profiler](https://docs.unity3d.com/2022.3/Documentation/Manual/Profiler.html)',
 '- [Unity 动画曲线](https://docs.unity3d.com/2022.3/Documentation/Manual/animeditor-AnimationCurves.html)',
 '- [HybridCLR 官方文档（后续学习，项目尚未接入）](https://www.hybridclr.cn/docs/intro)','',
 '外部资料会更新；学习时核对当前包版本与示例API，不把不同版本接口直接复制到项目。']
appendix='\n'.join(lines)
for name,title in [('probe-v1.png','V1模型'),('probe-v2.png','同一客户端加载V2模型'),('hospital-panel.png','医院终端实际面板')]:
    if (work/name).exists():appendix+=f'\n\n### {title}\n\n![{title}](验收证据/{name})\n'
build_report=root.parent/'PlayerAnimationWork/WarningCleanup/build-result.txt'
if build_report.exists():
    appendix+='\n\n### 最新全场景构建\n\n```text\n'+build_report.read_text(encoding='utf-8-sig')+'\n```\n'
    shutil.copy2(build_report,out/'验收证据/full-project-build.txt')
appendix+='\n\n# 附录F：W3与W4实测证据（2026-12-02）\n\n以下报告来自已完成的Unity验收，本次导出只整理资料，没有重新运行游戏。W3收费版本42项、W4自由探索版本55项；截图与报告放在分开的目录，避免同名文件互相覆盖。\n'
for folder,title,screens in [
    ('W3Experience','W3列车与收费返程',['destinations.png','relay-fault.png','relay-restored.png']),
    ('W4Experience','W4自由探索与可选支线',['contract-panel.png','combat.png','shop.png'])]:
    source=root.parent/'PlayerAnimationWork'/folder
    target=out/'验收证据'/folder;target.mkdir(exist_ok=True)
    report=source/'result.txt'
    appendix+=f'\n\n## {title}\n'
    if report.exists():
        content=report.read_text(encoding='utf-8-sig',errors='replace')
        appendix+='\n```text\n'+content.strip()+'\n```\n'
        shutil.copy2(report,target/'result.txt')
    else:
        appendix+='\n本机未找到报告，不能仅凭正文代替验收证据。\n'
    for name in screens:
        image=source/name
        if image.exists():
            shutil.copy2(image,target/name)
            appendix+=f'\n\n![{title}：{name}](验收证据/{folder}/{name})\n'
    for extra in ['audit.txt','scene-audit.txt','progress.txt']:
        if (source/extra).exists():shutil.copy2(source/extra,target/extra)
for name in ['W3列车中转站演示流程.md','W4自由探索与可选支线.md']:
    shutil.copy2(root/'docs'/name,out/'验收证据'/name)
stamp=datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=8))).isoformat(timespec='seconds')
appendix+='\n\n# 附录H：堡垒、攻城、生存与复活的近期验收\n\n以下为已有运行报告，本次导出没有重新执行Unity测试。47项与24项覆盖不同版本，不视为当前版本71项完整回归。\n'
for name in ['W2攻城运行验收.txt','状态与复活运行验收.txt','状态与复活构建结果.txt','W2无缝村庄道路与房门验收.md','W2写实核心堡垒接入与验收.md','W2攻城与生存系统.md','状态面板与死亡掉落.md','面试Demo补齐清单.md']:
    source=root/'docs'/name
    if source.exists():
        shutil.copy2(source,out/'验收证据'/name)
        appendix+='\n## '+name+'\n\n'+(source.read_text(encoding='utf-8-sig') if name.endswith('.txt') else '详见随附文件：['+name+'](验收证据/'+name+')')+'\n'
manifest={'generatedAt':stamp,'sourceCommit':git('rev-parse','HEAD').strip(),
          'workingTreeDirty':bool(git('status','--porcelain').strip()),
          'sourceCommitTitle':git('log','-1','--format=%s').strip(),
          'sourceDocumentSha256':hashlib.sha256(body.encode('utf-8')).hexdigest(),
          'sourceFiles':len(paths),'sourceLines':total,
          'note':'文档生成时间不是Unity验收运行时间；验证结果来自所附报告，文档源可能含本次尚未提交的编辑。'}
appendix+='\n\n# 附录G：版本、统计与复习完成标准\n\n```json\n'+json.dumps(manifest,ensure_ascii=False,indent=2)+'\n```\n'
appendix+='\n学习完成标准：能解释购票与退款不变量；能演示检查点恢复；能区分可选支线与环境敌人；能说清自动验收覆盖和未覆盖的路径。源码索引数量自动生成，不等于个人手写工作量。\n'
(out/'版本信息.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
full=body+'\n\n'+appendix+'\n'
# CommonMark requires a boundary after punctuation-ending bold labels in Chinese prose.
full=re.sub(r'\*\*([^*\n]+)\*\*(?=\S)',r'**\1** ',full)
mdname='MedusaHorror_Unity客户端开发学习与面试手册.md'
(out/mdname).write_text(full,encoding='utf-8')
md=MarkdownIt('commonmark',{'html':False}).enable('table')
rendered=md.render(full)
headings=[];used={}
def heading(match):
    level,title=match.group(1),match.group(2);text=re.sub('<[^>]+>','',title)
    slug='section-'+str(len(headings)+1);headings.append((int(level),text,slug))
    return f'<h{level} id="{slug}">{title}</h{level}>'
rendered=re.sub(r'<h([1-3])>(.*?)</h\1>',heading,rendered)
toc=''.join(f'<a class="level{l}" href="#{slug}">{html.escape(title)}</a>' for l,title,slug in headings)
css='''*{box-sizing:border-box}body{margin:0;background:#f3f5f7;color:#23313f;font-family:"Microsoft YaHei","Segoe UI",sans-serif;line-height:1.85}nav{position:fixed;left:0;top:0;bottom:0;width:290px;overflow:auto;background:#132737;color:#dce6ee;padding:24px 18px}nav a{display:block;color:inherit;text-decoration:none;font-size:13px;padding:4px 0}nav a:hover{color:#7ee1c9}nav .level2{padding-left:12px}nav .level3{padding-left:24px;color:#b3c6d6}main{max-width:1120px;margin-left:310px;padding:42px 48px 100px;background:white}h1,h2,h3{line-height:1.45;color:#123e53;scroll-margin-top:20px}h1{font-size:30px;border-bottom:3px solid #25a48f;padding-bottom:14px;margin-top:46px}h2{font-size:24px;margin-top:34px}h3{font-size:19px}p,li{font-size:16px}a{color:#087b87}blockquote{margin:20px 0;border-left:4px solid #25a48f;background:#edf8f5;padding:12px 20px}table{border-collapse:collapse;width:100%;font-size:13px;margin:22px 0;overflow-wrap:anywhere}th,td{border:1px solid #cbd8df;padding:9px 12px;text-align:left;vertical-align:top}th{background:#e6f1f3}tr:nth-child(even){background:#f6f9fa}code{background:#eef2f5;padding:2px 5px;border-radius:4px}pre{background:#132737;color:#dfefed;padding:18px;overflow:auto;white-space:pre-wrap}pre code{background:none;padding:0}img{max-width:100%;border:1px solid #cad6dd}footer{color:#667;font-size:13px;margin-top:50px}@media(max-width:900px){nav{position:static;width:auto;max-height:330px}main{margin:0;padding:24px}}@media print{nav{display:none}main{margin:0;padding:0;max-width:none}h1{break-before:page}h1:first-child{break-before:auto}a{color:inherit}pre,table{font-size:10px}p,li{font-size:11px}tr{break-inside:avoid}}'''
css+='table th:last-child,table td:last-child{min-width:64px;white-space:normal}table code{overflow-wrap:anywhere} @page{size:A4;margin:15mm}'
css+='@media print{body{background:white}h1,h2,h3{break-after:avoid;page-break-after:avoid}img{break-inside:avoid}footer{background:white}}'
document=f'<!doctype html><html lang="zh-CN"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>MedusaHorror Unity学习与面试手册</title><style>{css}</style></head><body><nav><h2 style="color:white">学习导航</h2>{toc}</nav><main>{rendered}<footer>生成依据：项目源码、Git历史及实测报告。检索源码请使用编辑器或Ctrl+F；打印可在浏览器选择另存为PDF。</footer></main></body></html>'
(out/'MedusaHorror_Unity客户端开发学习与面试手册.html').write_text(document,encoding='utf-8')
for name in ['probe-v1.png','probe-v2.png','hospital-panel.png']:
    if (work/name).exists():shutil.copy2(work/name,out/'验收证据'/name)
readme='''更新日期：2026-12-11。先打开 MedusaHorror_Unity客户端开发学习与面试手册.html，左侧目录可跳转；Markdown为可编辑版本。
新增第33—39章：写实堡垒、攻城、生存、死亡掉落复活、界面与技能移除、问题复盘、面试Demo详细清单。
PDF只有在本次重新生成后才代表最新版本，旧PDF应存入历史版本，避免误读。
本次新增第29—32章：列车收费与恢复、W4自由探索与可选支线、真实问题复盘、学习练习与面试讲解。
所有列车线路单程200信用点，返回堡垒也收费。W4支线不限制探索和撤离。
W3最新运行验收42项、W4最新55项通过；证据放在验收证据/W3Experience和W4Experience。
先读01、05、13、19—21章，再阅读全篇与源码索引。不要只背结论，每章至少复现一个练习。
验收证据保存了资源更新报告。旧客户端V1到V2是资源更新，不是C#代码热更新。
项目仍有原型边界；面试时按自己真正理解、操作过的范围讲述，诚实说明AI辅助。
'''
(out/'先读我.txt').write_text(readme,encoding='utf-8')
print(json.dumps({'output':str(out),'characters':len(full),'sourceFiles':len(paths),'sourceLines':total,'headings':len(headings)},ensure_ascii=False))
