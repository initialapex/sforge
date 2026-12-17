#!/bin/sh
. "$(dirname "$0")/../_support/repo.sh"
new_repo settings
parser_project
setup_sforge
parser_branch
parser_study_in_report
# The developer asked one question (Q1) and the agent corrected F1 in place, as the forge-study-qa case does.
report=$(ls -d .claude/worktrees/*-parser-review)/.sforge/report.html
sed -i \
  -e 's|<p>空字串輸入會讓 Parse 丟例外（F1），|<p>結尾的分號或沒有 "=" 的 pair 會讓 Parse 丟例外（F1，依 Q1 修正），|' \
  -e 's|<td>空字串輸入時 Parse 丟 IndexOutOfRangeException</td>|<td>結尾的分號或沒有 "=" 的 pair 讓 Parse 丟 IndexOutOfRangeException <span class="revised">已修正</span></td>|' \
  -e 's|<h3>空字串輸入時 Parse 丟 IndexOutOfRangeException</h3></div>|<h3>結尾的分號或沒有 "=" 的 pair 讓 Parse 丟 IndexOutOfRangeException</h3><span class="revised" data-revised="Q1">已修正 · 見 <a href="#Q1">Q1</a></span></div>\n      <details class="was"><summary>修正前的寫法</summary><del>空字串輸入時 Parse 丟 IndexOutOfRangeException。</del>（空字串在 IsNullOrWhiteSpace 就回傳空的 dictionary，到不了迴圈。）</details>|' \
  -e 's|<p>空字串沒有 "="，|<p>"a=1;" 切出的最後一個 pair 是空字串，沒有 "="，|' \
  -e 's|<h2>問答 <span class="n"></span></h2>|<h2>問答 <span class="n">1 題</span></h2>|' \
  -e 's|<div class="empty">還沒有問答。.*</div>|<div class="qa" id="Q1" data-question="Q1">\n      <div class="q"><span class="qid">Q1</span>F1 說空字串會丟例外，可是 Parse 一開始的 IsNullOrWhiteSpace 不是就回傳空的 dictionary 了嗎？<span class="when">10:30</span></div>\n      <div class="a"><p>對，F1 寫錯了。空字串在第 9 行就回傳；會丟例外的是結尾的分號（"a=1;"）或沒有 "=" 的 pair。F1 已改寫，見 <a href="#F1">F1</a>。</p></div>\n    </div>|' \
  "$report"
grep -q 'data-revised="Q1"' "$report"
grep -q 'data-question="Q1"' "$report"
