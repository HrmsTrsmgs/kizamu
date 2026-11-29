// Read the heading IDs and the corresponding accessible-name references without validating them.
export function readHeadingReferences(regions: HTMLElement[], headings: HTMLElement[]) {
  return {
    headingIds: headings.map(heading => heading.id),
    references: regions.map(region => region.getAttribute('aria-labelledby')),
  }
}
