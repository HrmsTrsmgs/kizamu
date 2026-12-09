/**
 * 各領域が対応する見出しを参照しているか照合するための識別子を取得します。
 * @param regions 見出しを参照する aria-labelledby 属性を調べる領域。
 * @param headings 各領域から参照される見出し要素。
 * @returns 見出しの識別子の一覧と、領域が実際に参照する識別子の一覧。
 */
export function readHeadingReferences(regions: HTMLElement[], headings: HTMLElement[]) {
  return {
    /** 見出し要素の ID を画面に現れる順で並べた配列。 */
    headingIds: headings.map(
      /** @param heading 参照との照合に使う ID を持つ見出し要素。 */
      heading => heading.id),
    /** 各領域の aria-labelledby 属性。属性がない要素には null が入る。 */
    references: regions.map(
      /** @param region 見出しへの参照を読み取る領域要素。 */
      region => region.getAttribute('aria-labelledby')),
  }
}
