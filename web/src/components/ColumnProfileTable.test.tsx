import { render, screen, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import type { Column } from '../api/types';
import { ColumnProfileTable } from './ColumnProfileTable';

const columns: Column[] = [
  {
    name: 'CustomerId', declaredType: 'INTEGER', nullable: false, primaryKey: true, unique: true,
    profile: { nullRatio: 0, distinctCount: 59, min: '1', max: '59', topValues: ['1', '2'], pattern: 'numericId' },
  },
  {
    name: 'Email', declaredType: 'NVARCHAR(60)', nullable: true, primaryKey: false, unique: true,
    profile: { nullRatio: 0.05, distinctCount: 1234, min: null, max: null, topValues: ['a@b.com'], pattern: 'email' },
  },
  { name: 'Photo', declaredType: 'BLOB', nullable: true, primaryKey: false, unique: false, profile: null },
];

describe('ColumnProfileTable', () => {
  it('renders each column with key badges, null ratio, distinct count, pattern and top values', () => {
    render(<ColumnProfileTable columns={columns} />);

    const id = within(screen.getByRole('listitem', { name: 'CustomerId' }));
    expect(id.getByText('PK')).toBeInTheDocument();
    expect(id.getByText('numeric id')).toBeInTheDocument();

    const email = within(screen.getByRole('listitem', { name: 'Email' }));
    expect(email.getByText('unique')).toBeInTheDocument();
    expect(email.getByText('5%')).toBeInTheDocument();
    expect(email.getByText('1,234')).toBeInTheDocument();
    expect(email.getByText('email')).toBeInTheDocument();
    expect(email.getByText('a@b.com', { exact: false })).toBeInTheDocument();
  });

  it('shows placeholders for columns without a profile', () => {
    render(<ColumnProfileTable columns={columns} />);

    const photo = within(screen.getByRole('listitem', { name: 'Photo' }));
    expect(photo.getAllByText('—')).toHaveLength(3);
    expect(photo.queryByText(/Top values/)).not.toBeInTheDocument();
  });
});
