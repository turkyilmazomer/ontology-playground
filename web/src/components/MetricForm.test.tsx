import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import type { MetricFacts } from '../api/guided';
import { columnReference, MetricForm } from './AnswerForms';

const facts: MetricFacts = {
  custom: false,
  template: null,
  choices: [
    { label: 'Revenue', description: 'Money.', grain: 'InvoiceLine', expression: 'SUM(InvoiceLine.UnitPrice * InvoiceLine.Quantity)', format: 'currency' },
    { label: 'Invoice totals', description: null, grain: 'Invoice', expression: 'SUM(Invoice.Total)', format: 'currency' },
  ],
  tables: [
    { name: 'Invoice', label: 'Invoice', columns: ['InvoiceId', 'Total'] },
    { name: 'InvoiceLine', label: 'Invoice Line', columns: ['UnitPrice', 'Quantity'] },
  ],
};

function renderForm(overrides: Partial<Parameters<typeof MetricForm>[0]> = {}) {
  const props = { current: null, disabled: false, submitLabel: 'Submit answer', facts, onSubmit: vi.fn(), onCheck: vi.fn().mockResolvedValue({ value: 2328.6, sql: 'SELECT (…) AS value FROM "InvoiceLine"', error: null }), ...overrides };
  render(<MetricForm {...props} />);
  return props;
}

describe('MetricForm', () => {
  it('fills the editor from a choice, checks the value and submits the definition', async () => {
    const props = renderForm();

    await userEvent.click(screen.getByRole('radio', { name: /Revenue/ }));
    expect(screen.getByLabelText(/Metric label/)).toHaveValue('Revenue');
    expect(screen.getByLabelText(/Grain/)).toHaveValue('InvoiceLine');
    await userEvent.click(screen.getByRole('button', { name: 'Check' }));

    expect(props.onCheck).toHaveBeenCalledWith('InvoiceLine', 'SUM(InvoiceLine.UnitPrice * InvoiceLine.Quantity)');
    expect(await screen.findByText('Value on this database: 2,328.60')).toBeInTheDocument();
    expect(screen.getByText('The query that ran')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Submit answer' }));
    expect(props.onSubmit).toHaveBeenCalledWith({
      metric: { label: 'Revenue', description: 'Money.', grain: 'InvoiceLine', expression: 'SUM(InvoiceLine.UnitPrice * InvoiceLine.Quantity)', format: 'currency' },
    });
  });

  it('starts from the rule template, inserts column references and shows guard errors', async () => {
    const onCheck = vi.fn().mockResolvedValue({ value: null, sql: null, error: 'Write columns as Table.Column.' });
    renderForm({
      facts: { ...facts, choices: [], template: { label: 'Units', description: null, grain: 'InvoiceLine', expression: 'SUM(', format: 'number' } },
      onCheck,
    });

    expect(screen.queryByRole('radiogroup')).not.toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Quantity' }));
    expect(screen.getByLabelText(/Expression/)).toHaveValue('SUM(InvoiceLine.Quantity');
    await userEvent.click(screen.getByRole('button', { name: 'Check' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Write columns as Table.Column.');
  });

  it('reports a failed check request', async () => {
    renderForm({ onCheck: vi.fn().mockRejectedValue(new Error('Session not found or expired.')) });

    await userEvent.click(screen.getByRole('radio', { name: /Invoice totals/ }));
    await userEvent.click(screen.getByRole('button', { name: 'Check' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Session not found or expired.');
  });

  it('quotes names that are not plain words', () => {
    expect(columnReference('Order Details', 'UnitPrice')).toBe('"Order Details".UnitPrice');
    expect(columnReference('t', 'a"b')).toBe('t."a""b"');
  });
});
