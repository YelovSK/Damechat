import { Pipe, type PipeTransform } from '@angular/core';

/** 6240 milliseconds become 6.2s, 65000 become 1m 5s. */
@Pipe({ name: 'duration' })
export class DurationPipe implements PipeTransform {
  transform(milliseconds: number): string {
    if (milliseconds < 59_950) {
      return `${(milliseconds / 1000).toFixed(1)}s`;
    }

    const seconds = Math.round(milliseconds / 1000);
    return `${Math.floor(seconds / 60)}m ${seconds % 60}s`;
  }
}
