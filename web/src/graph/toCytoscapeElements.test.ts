import { describe, expect, it } from 'vitest';
import type { Ontology, Provenance } from '../api/types';
import { edgeIdsForItem, edgeLabel, toCytoscapeElements } from './toCytoscapeElements';

const direct: Provenance = { kind: 'directMapping', confidence: null, evidence: [], rationale: null };
const inferred: Provenance = { kind: 'inferred', confidence: 0.98, evidence: [], rationale: null };

const ontology: Ontology = {
  baseIri: 'https://example.org/test/',
  classes: [
    { id: 'Track', label: 'Track', sourceTable: 'Track', provenance: direct, role: 'concept', description: null, synonyms: [] },
    { id: 'Album', label: 'Album', sourceTable: 'Album', provenance: direct, role: 'concept', description: null, synonyms: [] },
    { id: 'Genre', label: 'Genre', sourceTable: 'Genre', provenance: direct, role: 'enumeration', description: null, synonyms: [] },
  ],
  objectProperties: [
    {
      id: 'Track.ref-AlbumId', label: 'Track → Album', domain: 'Track', range: 'Album', sourceForeignKeyId: 'Track.AlbumId->Album.AlbumId',
      characteristics: [], provenance: inferred, source: 'foreignKey', inverseName: null, superProperties: [],
    },
    {
      id: 'Track.hasGenre', label: 'hasGenre', domain: 'Track', range: 'Genre', sourceForeignKeyId: 'Track.GenreId->Genre.GenreId',
      characteristics: ['functional'], provenance: direct, source: 'foreignKey', inverseName: null, superProperties: [],
    },
  ],
  dataProperties: [
    { id: 'Track.Name', label: 'Name', domain: 'Track', sourceTable: 'Track', sourceColumn: 'Name', range: 'xsdString', provenance: direct },
    { id: 'Track.AlbumId', label: 'AlbumId', domain: 'Track', sourceTable: 'Track', sourceColumn: 'AlbumId', range: 'xsdInteger', provenance: direct },
  ],
};

describe('toCytoscapeElements', () => {
  it('creates one node per class with its attribute count', () => {
    const nodes = toCytoscapeElements(ontology).filter((element) => element.group === 'nodes');

    expect(nodes.map((node) => node.data)).toEqual([
      { id: 'Track', label: 'Track', attributes: 2 },
      { id: 'Album', label: 'Album', attributes: 0 },
      { id: 'Genre', label: 'Genre', attributes: 0 },
    ]);
    expect(nodes.map((node) => node.classes)).toEqual(['', '', 'enumeration']);
  });

  it('labels named relationships with their name and finds edges for a guided item', () => {
    const edges = toCytoscapeElements(ontology).filter((element) => element.group === 'edges');

    expect(edges[1]?.data.label).toBe('hasGenre');
    expect(edgeIdsForItem(ontology, 'Track.GenreId')).toEqual(['edge:Track.hasGenre']);
    expect(edgeIdsForItem(ontology, 'Track')).toEqual([]);
  });

  it('creates edges from domain to range and marks inferred ones', () => {
    const [edge] = toCytoscapeElements(ontology).filter((element) => element.group === 'edges');


    expect(edge?.data).toMatchObject({ source: 'Track', target: 'Album', label: 'AlbumId', confidence: 0.98 });
    expect(edge?.classes).toBe('inferred');
  });
});

describe('edgeLabel', () => {
  it.each([
    ['InvoiceLine.ref-TrackId', 'TrackId'],
    ['Order.ref-A-B', 'A, B'],
    ['Plain', 'Plain'],
  ])('labels %s as %s', (id, expected) => {
    expect(edgeLabel(id)).toBe(expected);
  });
});
