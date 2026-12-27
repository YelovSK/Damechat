import { Pipe, type PipeTransform } from '@angular/core';

const LARGE = new Intl.NumberFormat('en', { style: 'currency', currency: 'USD' });
const SMALL = new Intl.NumberFormat('en', { style: 'currency', currency: 'USD', minimumFractionDigits: 0, maximumSignificantDigits: 2 });

/** 12.345 becomes $12.35, but 0.000397 becomes $0.0004. */
export function formatCost(dollars: number): string {
  return (dollars < 1 ? SMALL : LARGE).format(dollars);
}

@Pipe({ name: 'cost' })
export class CostPipe implements PipeTransform {
  readonly transform = formatCost;
}
