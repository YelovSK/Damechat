import { Pipe, type PipeTransform } from '@angular/core';

const FORMAT = new Intl.NumberFormat('en', { notation: 'compact', maximumFractionDigits: 1 });

/** 32000 becomes 32K. */
@Pipe({ name: 'compactNumber' })
export class CompactNumberPipe implements PipeTransform {
  transform(value: number): string {
    return FORMAT.format(value);
  }
}
