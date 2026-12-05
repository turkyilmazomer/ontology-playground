import type { ElementDefinition } from 'cytoscape';
import type { Ontology } from '../api/types';

const referencePrefix = '.ref-';

/** Readable edge label from an object property id such as "InvoiceLine.ref-TrackId" → "TrackId". */
export function edgeLabel(objectPropertyId: string): string {
  const index = objectPropertyId.indexOf(referencePrefix);
  return index < 0 ? objectPropertyId : objectPropertyId.slice(index + referencePrefix.length).replaceAll('-', ', ');
}

/**
 * Converts an ontology to Cytoscape elements: one node per class (with its attribute count)
 * and one edge per object property. Inferred relationships get the "inferred" class.
 */
export function toCytoscapeElements(ontology: Ontology): ElementDefinition[] {
  const attributeCounts = new Map<string, number>();
  for (const property of ontology.dataProperties) {
    attributeCounts.set(property.domain, (attributeCounts.get(property.domain) ?? 0) + 1);
  }

  const nodes: ElementDefinition[] = ontology.classes.map((ontClass) => ({
    group: 'nodes',
    data: {
      id: ontClass.id,
      label: ontClass.label,
      attributes: attributeCounts.get(ontClass.id) ?? 0,
    },
  }));

  const edges: ElementDefinition[] = ontology.objectProperties.map((property) => {
    const inferred = property.provenance.kind === 'inferred';
    return {
      group: 'edges',
      data: {
        id: `edge:${property.id}`,
        source: property.domain,
        target: property.range,
        label: edgeLabel(property.id),
        confidence: property.provenance.confidence,
      },
      classes: inferred ? 'inferred' : '',
    };
  });

  return [...nodes, ...edges];
}
