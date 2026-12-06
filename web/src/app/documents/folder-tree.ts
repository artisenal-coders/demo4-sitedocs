import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core'
import { CATEGORIES, DocumentCategory, DocumentSummary } from '../core/models'
import { Icon } from '../ui/icon'

/** Discipline folders with counts. Presentational: data in, selection out. */
@Component({
  selector: 'app-folder-tree',
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <nav aria-label="Folders">
      <ul class="tree">
        <li>
          <button type="button" class="tree-item" [attr.aria-current]="selected() === null ? 'true' : null"
                  (click)="select.emit(null)">
            <app-icon name="folder" [size]="18" />
            <span class="tree-label">All folders</span>
            <span class="tree-count">{{ summary()?.total ?? 0 }}</span>
          </button>
          <ul class="tree tree-nested">
            @for (c of categories; track c) {
              <li>
                <button type="button" class="tree-item" [attr.aria-current]="selected() === c ? 'true' : null"
                        (click)="select.emit(c)">
                  <app-icon name="folder" [size]="18" />
                  <span class="tree-label">{{ c }}</span>
                  <span class="tree-count">{{ count(c) }}</span>
                </button>
              </li>
            }
          </ul>
        </li>
      </ul>
    </nav>
  `
})
export class FolderTree {
  readonly summary = input<DocumentSummary | null>(null)
  readonly selected = input<DocumentCategory | null>(null)
  readonly select = output<DocumentCategory | null>()

  protected readonly categories = CATEGORIES
  private readonly counts = computed(() => new Map(this.summary()?.byCategory.map((x) => [x.key, x.count])))

  protected count(category: DocumentCategory): number {
    return this.counts().get(category) ?? 0
  }
}
