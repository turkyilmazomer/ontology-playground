import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import type { ForeignKey, OntClass, Table } from '../api/types';
import { ClassDetails } from './ClassDetails';

const ontClass: OntClass = {
  id: 'orders', label: 'orders', sourceTable: 'orders',
  provenance: { kind: 'directMapping', confidence: null, evidence: [], rationale: null },
  role: 'concept',
  description: null,
  synonyms: [],
};
const table: Table = { name: 'orders', rowCount: 1830, columns: [] };
const foreignKeys: ForeignKey[] = [
  {
    id: 'orders.customer_id->customers.id', fromTable: 'orders', fromColumns: ['customer_id'], toTable: 'customers', toColumns: ['id'],
    provenance: {
      kind: 'inferred', confidence: 1, rationale: null,
      evidence: [{ kind: 'value-coverage', description: '38 of 38 non-null values exist in customers.id.', value: 1 }],
    },
  },
  {
    id: 'shipments.order_id->orders.id', fromTable: 'shipments', fromColumns: ['order_id'], toTable: 'orders', toColumns: ['id'],
    provenance: { kind: 'directMapping', confidence: null, evidence: [], rationale: null },
  },
  {
    id: 'a.b->c.d', fromTable: 'a', fromColumns: ['b'], toTable: 'c', toColumns: ['d'],
    provenance: { kind: 'directMapping', confidence: null, evidence: [], rationale: null },
  },
];

describe('ClassDetails', () => {
  it('shows the source table, row count and only related relationships with evidence for inferred ones', () => {
    render(<ClassDetails ontClass={ontClass} table={table} foreignKeys={foreignKeys} />);

    expect(screen.getByText('1,830 rows', { exact: false })).toBeInTheDocument();
    expect(screen.getByText('orders.customer_id → customers.id')).toBeInTheDocument();
    expect(screen.getByText('shipments.order_id → orders.id')).toBeInTheDocument();
    expect(screen.queryByText('a.b → c.d')).not.toBeInTheDocument();
    expect(screen.getByText('inferred')).toBeInTheDocument();
    expect(screen.getByText('38 of 38 non-null values exist in customers.id.')).toBeInTheDocument();
  });
});
