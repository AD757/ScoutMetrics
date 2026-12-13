import Image from 'next/image';

interface PlayerPortraitProps {
  photoUrl: string | null | undefined;
  name: string;
  className?: string;
  imageClassName?: string;
  /** Pass true for images that are above the fold to disable lazy loading */
  priority?: boolean;
}

function getInitials(name: string): string {
  return name
    .split(' ')
    .slice(0, 2)
    .map((n) => n.charAt(0).toUpperCase())
    .join('');
}

export default function PlayerPortrait({ photoUrl, name, className, imageClassName, priority = false }: PlayerPortraitProps) {
  return (
    <div className={`relative bg-[#242424] overflow-hidden ${className ?? ''}`}>
      {photoUrl ? (
        <Image
          src={photoUrl}
          alt={name}
          fill
          sizes="(max-width: 640px) 50vw, (max-width: 1024px) 25vw, 200px"
          quality={90}
          priority={priority}
          className={imageClassName ?? 'object-contain'}
        />
      ) : (
        <div className="absolute inset-0 flex items-center justify-center text-white font-bold text-2xl">
          {getInitials(name)}
        </div>
      )}
    </div>
  );
}
