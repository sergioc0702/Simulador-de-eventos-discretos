namespace Simulador.Engine.Flow;

internal sealed partial class ProcessorState
{
    private readonly bool _pack, _unpack, _reverse;
    private readonly int? _unpackLimit;

    private void Pack(Station place)
    {
        var items = place.Items;
        var contents = new FlowEntity[place.Count - 1];
        var box = default(FlowEntity);
        var next = 0;
        for (var index = 0; index < place.Count; index++)
        {
            var item = items[index];
            if (item.Type == _outputType) box = item;
            else
            {
                Run.Recording?.Leave(item.Id);
                contents[next++] = item;
            }
            items[index] = default;
        }
        box = box with { Contents = contents };
        items[0] = box with { PreferredDestination = PreselectOnEntry(box) };
        _content += 1 - place.Count;
        place.Head = 0;
        place.Count = 1;
        _partCounts!.CopyTo(_missing!, 0);
    }

    private void Unpack(Station place)
    {
        var box = place.Items[0];
        var contents = box.Contents!;
        var take = Math.Min(_unpackLimit ?? contents.Count, contents.Count);
        var outputs = take + 1;
        if (place.Items.Length < outputs) place.Items = new FlowEntity[outputs];
        for (var index = 0; index < take; index++)
        {
            var item = contents[_reverse ? contents.Count - 1 - index : index];
            Run.Recording?.Enter(item, Id);
            place.Items[index] = item with { PreferredDestination = PreselectOnEntry(item) };
        }
        box = box with { Contents = take == contents.Count ? null :
            (_reverse ? contents.Take(contents.Count - take) : contents.Skip(take)).ToArray() };
        place.Items[take] = box with { PreferredDestination = PreselectOnEntry(box) };
        _content += take;
        place.Head = 0;
        place.Count = outputs;
    }
}
