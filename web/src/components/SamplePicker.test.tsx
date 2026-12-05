import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import type { Sample } from '../api/types';
import { SamplePicker } from './SamplePicker';

const samples: Sample[] = [
  { id: 'chinook', title: 'Chinook', description: 'Music store', license: 'MIT', attribution: 'Luis Rocha' },
  { id: 'northwind', title: 'Northwind', description: 'Trading company', license: 'MIT', attribution: 'JP White' },
];

describe('SamplePicker', () => {
  it('renders a card per sample and reports the chosen one', async () => {
    const onSelect = vi.fn();
    render(<SamplePicker samples={samples} error={null} onSelect={onSelect} />);

    await userEvent.click(screen.getByRole('button', { name: 'Open Northwind' }));

    expect(screen.getAllByRole('button')).toHaveLength(2);
    expect(screen.getByText('MIT · Luis Rocha')).toBeInTheDocument();
    expect(onSelect).toHaveBeenCalledWith(samples[1]);
  });

  it('shows loading and error states', () => {
    const { rerender } = render(<SamplePicker samples={null} error={null} onSelect={vi.fn()} />);
    expect(screen.getByText('Loading samples…')).toBeInTheDocument();

    rerender(<SamplePicker samples={null} error="Network down" onSelect={vi.fn()} />);
    expect(screen.getByRole('alert')).toHaveTextContent('Samples could not be loaded: Network down');
  });
});
