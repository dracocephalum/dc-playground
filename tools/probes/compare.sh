#!/usr/bin/env bash
# Sets what the runners wrote side by side, as a table in Markdown, and
# fails where they disagree on what was to be the same.
#
# A line a probe writes that begins with "same" is a claim that every
# runner that writes it writes it alike: its last word is the value, and
# what stands before it is what the value is of. A runner may make fewer
# claims than another, an emulated one that takes less; how many made each
# is said. Every other line is for reading.
#
#   compare.sh <the folder of result files>
set -euo pipefail

folder=$1
shopt -s nullglob
files=("$folder"/result-*.txt)
[ ${#files[@]} -gt 0 ] || { echo "No runner wrote a result."; exit 1; }

echo "## The runners"
echo
echo "| Runner | Processor | Library |"
echo "|---|---|---|"
for file in "${files[@]}"; do
  echo "| $(sed -n 's/^runner //p' "$file" | head -n 1) | $(sed -n 's/^processor //p' "$file" | head -n 1) | \`$(sed -n 's/^library //p' "$file" | head -n 1 | cut -c1-12)\` |"
done

echo
echo "## What was to be the same"
echo

# For each claim, the values the runners gave, and whether every runner
# gave one and all gave the same.
status=0
claims=$(grep -h '^same ' "${files[@]}" | sed 's/ [^ ]*$//' | sort -u || true)
if [ -z "$claims" ]; then
  echo "Nothing: the probe made no such claim."
else
  agreed=0
  byAll=0
  alone=0
  differing=
  while IFS= read -r claim; do
    values=$(grep -h -F "$claim " "${files[@]}" | grep "^same " | sed 's/.* //' | sort -u)
    gave=$(grep -l -F "$claim " "${files[@]}" | wc -l)
    if [ "$(echo "$values" | wc -l)" -eq 1 ]; then
      agreed=$((agreed + 1))
      [ "$gave" -ne ${#files[@]} ] || byAll=$((byAll + 1))
      [ "$gave" -ne 1 ] || alone=$((alone + 1))
    else
      differing+="$claim"$'\n'
    fi
  done <<< "$claims"

  echo "$agreed claim(s) agreed on every runner that made them: $byAll made by all ${#files[@]} runners, $alone by one alone, which nothing was held against."
  if [ -n "$differing" ]; then
    status=1
    echo
    echo "**These did not:**"
    echo
    echo "| Claim | Runner | Value |"
    echo "|---|---|---|"
    while IFS= read -r claim; do
      [ -n "$claim" ] || continue
      for file in "${files[@]}"; do
        value=$(grep -F "$claim " "$file" | grep "^same " | sed 's/.* //' | head -n 1)
        echo "| \`${claim#same }\` | $(sed -n 's/^runner //p' "$file" | head -n 1) | \`${value:-none}\` |"
      done
    done <<< "$differing"
  fi
fi

echo
echo "## What each runner wrote"
for file in "${files[@]}"; do
  echo
  echo "<details><summary>$(sed -n 's/^runner //p' "$file" | head -n 1)</summary>"
  echo
  echo '```text'
  cat "$file"
  echo '```'
  echo
  echo "</details>"
done

exit $status
