import { NgTemplateOutlet } from '@angular/common';
import { Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import type { Branch } from '@app/api/models';

@Component({
  selector: 'app-branch-tree',
  imports: [NgTemplateOutlet, RouterLink],
  templateUrl: './branch-tree.component.html',
  styleUrl: './branch-tree.component.css',
})
export class BranchTreeComponent {
  readonly chatId = input.required<number>();
  readonly branches = input.required<Branch[]>();
  readonly current = input.required<number | null>();

  readonly rename = output<Branch>();
  readonly delete = output<Branch>();

  protected readonly childrenByParent = computed(() => Map.groupBy(this.branches(), (branch) => branch.parentBranchId));
}
